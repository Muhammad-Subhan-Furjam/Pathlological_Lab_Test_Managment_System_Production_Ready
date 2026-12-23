using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public class DropdownOptionItem : INotifyPropertyChanged
    {
        private string _text = string.Empty;
        public string Text
        {
            get => _text;
            set
            {
                if (_text != value)
                {
                    _text = value;
                    OnPropertyChanged(nameof(Text));
                }
            }
        }

        private bool _isCustom;
        public bool IsCustom
        {
            get => _isCustom;
            set
            {
                if (_isCustom != value)
                {
                    _isCustom = value;
                    OnPropertyChanged(nameof(IsCustom));
                }
            }
        }

        public ParameterInputModel? ParentModel { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public override string ToString() => Text;
    }

    public class ParameterInputModel : INotifyPropertyChanged
    {
        public static readonly string[] AvailableFlags = new[] { "Normal", "High", "Low", "Positive", "Negative", "Compatible", "Non Compatible", "-" };
        public ObservableCollection<string> FlagOptions { get; } = new();

        public ParameterInputModel()
        {
            RefreshFlagOptions();
        }

        public void RefreshFlagOptions()
        {
            var desired = new List<string>(AvailableFlags);
            try
            {
                var customFlags = TestService.GetCustomOptionsForParameter(TestService.MemoryKeyFlag);
                foreach (var cf in customFlags)
                {
                    if (!string.IsNullOrWhiteSpace(cf) && !desired.Contains(cf, StringComparer.OrdinalIgnoreCase))
                    {
                        desired.Add(cf.Trim());
                    }
                }
            }
            catch { }

            for (int i = FlagOptions.Count - 1; i >= 0; i--)
            {
                if (!desired.Any(x => x.Equals(FlagOptions[i], StringComparison.OrdinalIgnoreCase)))
                    FlagOptions.RemoveAt(i);
            }
            for (int i = 0; i < desired.Count; i++)
            {
                string val = desired[i];
                int existingIdx = -1;
                for (int j = 0; j < FlagOptions.Count; j++)
                {
                    if (FlagOptions[j].Equals(val, StringComparison.OrdinalIgnoreCase)) { existingIdx = j; break; }
                }
                if (existingIdx < 0)
                    FlagOptions.Insert(Math.Min(i, FlagOptions.Count), val);
                else if (existingIdx != i && i < FlagOptions.Count)
                    FlagOptions.Move(existingIdx, i);
            }
        }

        private TestParameter _parameter = null!;
        public TestParameter Parameter
        {
            get => _parameter;
            set
            {
                _parameter = value;
                GenerateSuggestedNormalValues();
            }
        }
        public string ParamName => Parameter?.ParamName ?? "";
        public string? NormalRange => Parameter?.NormalRange;
        public string? Unit => Parameter?.Unit;

        public ObservableCollection<DropdownOptionItem> SuggestedNormalValues { get; } = new();

        public void GenerateSuggestedNormalValues()
        {
            SuggestedNormalValues.Clear();
            if (_parameter == null) return;

            var list = new List<DropdownOptionItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hiddenSet = TestService.GetHiddenOptionsForParameter(ParamName);

            void AddItem(string text, bool isCustom)
            {
                if (string.IsNullOrWhiteSpace(text)) return;
                string clean = text.Trim();
                if (hiddenSet.Contains(clean)) return; // Exclude hidden/deleted options

                if (seen.Add(clean))
                {
                    list.Add(new DropdownOptionItem
                    {
                        Text = clean,
                        IsCustom = isCustom,
                        ParentModel = this
                    });
                }
            }

            // 1. Load up to 10 stored custom/remembered options for this parameter from SQLite database (newest first)
            try
            {
                var customOptions = TestService.GetCustomOptionsForParameter(ParamName);
                foreach (var opt in customOptions.Take(TestService.MaxMemoryItems))
                {
                    AddItem(opt, true);
                }
            }
            catch
            {
            }

            // 2. If DefaultVal is valid and non-dash, add it
            if (!string.IsNullOrWhiteSpace(_parameter.DefaultVal) && _parameter.DefaultVal != "-")
            {
                AddItem(_parameter.DefaultVal, false);
            }

            double min = _parameter.MinVal;
            double max = _parameter.MaxVal;
            string normal = _parameter.NormalRange?.Trim() ?? "";

            // 3. Try parsing numeric bounds if min/max are not strictly defined
            if ((min <= 0 && max <= 0) || min >= max)
            {
                ParseRangeFromString(normal, out min, out max);
            }

            // 4. Numeric range generation: always display 5 random values within [min, max]
            if (max > min && max > 0)
            {
                double span = max - min;
                var rng = Random.Shared;

                bool hasDecimals = (min % 1 != 0) || (max % 1 != 0) || (span <= 5.0 && span > 0);
                int decimals = (span <= 2.0) ? 2 : (hasDecimals ? 1 : 0);

                string FormatCandidate(double rawVal, int dec)
                {
                    double clamped = Math.Clamp(rawVal, min, max);
                    if (span >= 1000 && dec == 0)
                    {
                        double step50 = Math.Round(clamped / 50.0) * 50.0;
                        if (step50 >= min && step50 <= max)
                            return ((int)step50).ToString();
                        return ((int)Math.Round(clamped)).ToString();
                    }
                    if (dec == 0)
                        return ((int)Math.Round(clamped)).ToString();
                    if (dec == 1)
                        return clamped.ToString("0.0");
                    return clamped.ToString("0.00");
                }

                int randomAdded = 0;
                // Stratified bands first so values span the normal reference range randomly
                for (int band = 0; band < 5; band++)
                {
                    double bandStart = 0.06 + (band * 0.176);
                    double bandEnd = bandStart + 0.176;
                    for (int attempt = 0; attempt < 8; attempt++)
                    {
                        double ratio = bandStart + rng.NextDouble() * (bandEnd - bandStart);
                        string formatted = FormatCandidate(min + span * ratio, decimals);
                        if (!hiddenSet.Contains(formatted) && seen.Add(formatted))
                        {
                            list.Add(new DropdownOptionItem { Text = formatted, IsCustom = false, ParentModel = this });
                            randomAdded++;
                            break;
                        }
                    }
                }

                // Fill up to 5 random values if any band collided (increase precision to 1 decimal if needed for small integer spans)
                int fallbackDec = (decimals == 0 && span > 0 && span < 6) ? 1 : decimals;
                for (int attempt = 0; attempt < 40 && randomAdded < 5; attempt++)
                {
                    double ratio = 0.02 + rng.NextDouble() * 0.96;
                    string formatted = FormatCandidate(min + span * ratio, fallbackDec);
                    if (!hiddenSet.Contains(formatted) && seen.Add(formatted))
                    {
                        list.Add(new DropdownOptionItem { Text = formatted, IsCustom = false, ParentModel = this });
                        randomAdded++;
                    }
                }
            }
            else
            {
                // 5. Qualitative or Text-based Normal Ranges
                string upperNorm = normal.ToUpper();
                if (upperNorm.Contains("NEGATIVE"))
                {
                    AddItem("Negative", false);
                    AddItem("NEGATIVE", false);
                    AddItem("NIL", false);
                }
                else if (upperNorm.Contains("NON-REACTIVE") || upperNorm.Contains("NON REACTIVE"))
                {
                    AddItem("Non-Reactive", false);
                    AddItem("NON-REACTIVE", false);
                }
                else if (upperNorm.Contains("NORMAL"))
                {
                    AddItem("Normal", false);
                    AddItem("NORMAL", false);
                }
                else if (upperNorm.Contains("NIL"))
                {
                    AddItem("NIL", false);
                    AddItem("Nil", false);
                }
                else if (upperNorm.Contains("COMPATIBLE"))
                {
                    AddItem("Compatible", false);
                }
                else if (upperNorm.Contains("A/B/AB/O"))
                {
                    AddItem("A Positive", false);
                    AddItem("B Positive", false);
                    AddItem("O Positive", false);
                    AddItem("AB Positive", false);
                    AddItem("A Negative", false);
                    AddItem("B Negative", false);
                    AddItem("O Negative", false);
                    AddItem("AB Negative", false);
                }
                else if (!string.IsNullOrWhiteSpace(normal) && normal.Length <= 20)
                {
                    AddItem(normal, false);
                }
            }

            foreach (var item in list)
            {
                SuggestedNormalValues.Add(item);
            }
        }

        public void SaveCustomOption(string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string cleanVal = val.Trim();
            if (cleanVal == "-") return;

            TestService.SaveCustomOptionForParameter(ParamName, cleanVal);

            var existing = SuggestedNormalValues.FirstOrDefault(x => x.Text.Equals(cleanVal, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                SuggestedNormalValues.Insert(0, new DropdownOptionItem
                {
                    Text = cleanVal,
                    IsCustom = true,
                    ParentModel = this
                });
            }
            else
            {
                existing.IsCustom = true;
                int idx = SuggestedNormalValues.IndexOf(existing);
                if (idx > 0) SuggestedNormalValues.Move(idx, 0);
            }

            // Enforce max 10 remembered custom options in the dropdown list
            var customItems = SuggestedNormalValues.Where(x => x.IsCustom).ToList();
            for (int i = TestService.MaxMemoryItems; i < customItems.Count; i++)
            {
                SuggestedNormalValues.Remove(customItems[i]);
            }

            if (!string.Equals(_resultValue, cleanVal, StringComparison.Ordinal))
            {
                ResultValue = cleanVal;
            }
        }

        public void DeleteCustomOption(string val)
        {
            if (string.IsNullOrWhiteSpace(val)) return;
            string cleanVal = val.Trim();

            TestService.DeleteCustomOptionForParameter(ParamName, cleanVal);

            var item = SuggestedNormalValues.FirstOrDefault(x => x.Text.Equals(cleanVal, StringComparison.OrdinalIgnoreCase));
            if (item != null)
            {
                SuggestedNormalValues.Remove(item);
            }
        }

        private static void ParseRangeFromString(string normal, out double min, out double max)
        {
            min = 0;
            max = 0;
            if (string.IsNullOrWhiteSpace(normal)) return;

            var upToMatch = System.Text.RegularExpressions.Regex.Match(normal, @"(?:UP TO|<|<=)\s*([0-9,]+(?:\.[0-9]+)?)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (upToMatch.Success && double.TryParse(upToMatch.Groups[1].Value.Replace(",", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double upToVal))
            {
                min = 0;
                max = upToVal;
                return;
            }

            var rangeMatch = System.Text.RegularExpressions.Regex.Match(normal, @"([0-9,]+(?:\.[0-9]+)?)\s*(?:-|–|—|\bto\b)\s*([0-9,]+(?:\.[0-9]+)?)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (rangeMatch.Success)
            {
                if (double.TryParse(rangeMatch.Groups[1].Value.Replace(",", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double parsedMin) &&
                    double.TryParse(rangeMatch.Groups[2].Value.Replace(",", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double parsedMax))
                {
                    min = parsedMin;
                    max = parsedMax;
                }
            }
        }

        private string? _resultValue = "";
        public string? ResultValue
        {
            get => _resultValue;
            set
            {
                if (value != null && value.Length > 25)
                {
                    value = value.Substring(0, 25);
                }
                _resultValue = value;
                OnPropertyChanged(nameof(ResultValue));

                if (string.IsNullOrWhiteSpace(_resultValue))
                {
                    _isFlagManuallySet = false;
                    _flag = "-";
                    OnPropertyChanged(nameof(Flag));
                }
                else
                {
                    CalculateFlag(force: true);
                }
            }
        }

        private bool _isFlagManuallySet = false;
        public bool IsFlagManuallySet
        {
            get => _isFlagManuallySet;
            set => _isFlagManuallySet = value;
        }

        private string _flag = "-";
        public string Flag
        {
            get => _flag;
            set
            {
                string cleanVal = (value ?? "-").Trim();
                if (cleanVal.Length > 25)
                {
                    cleanVal = cleanVal.Substring(0, 25);
                }
                if (_flag != cleanVal)
                {
                    _flag = cleanVal;
                    _isFlagManuallySet = true;
                    OnPropertyChanged(nameof(Flag));
                }
            }
        }

        public void CalculateFlag(bool force = false)
        {
            if (_isFlagManuallySet && !force) return;

            string evaluated = ClinicalFlagEvaluator.EvaluateFlag(
                ParamName,
                _resultValue,
                NormalRange,
                Parameter?.MinVal ?? 0,
                Parameter?.MaxVal ?? 0,
                _flag);

            if (_flag != evaluated)
            {
                _flag = evaluated;
                OnPropertyChanged(nameof(Flag));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class OrderedTestItemModel : INotifyPropertyChanged
    {
        public TestTemplate Template { get; set; } = null!;
        public string TestCode => Template.TestCode;
        public string TestName => Template.TestName;
        public double Price => Template.Price;
        public ObservableCollection<ParameterInputModel> Parameters { get; set; } = new();

        private int _sequentialNumber = 1;
        public int SequentialNumber
        {
            get => _sequentialNumber;
            set
            {
                if (_sequentialNumber != value)
                {
                    _sequentialNumber = value;
                    OnPropertyChanged(nameof(SequentialNumber));
                    OnPropertyChanged(nameof(DisplayTitle));
                }
            }
        }

        public string CleanName => PdfReportService.CleanTestName(Template?.TestName);
        public string DisplayTitle => $"{SequentialNumber}. {CleanName}";

        private string? _adviceNote;
        private bool _isAdviceCustomized = false;

        public string? AdviceNote
        {
            get => _adviceNote;
            set
            {
                _adviceNote = value;
                OnPropertyChanged(nameof(AdviceNote));
                OnPropertyChanged(nameof(HasAdviceNote));
                OnPropertyChanged(nameof(AdviceButtonText));
                OnPropertyChanged(nameof(AdviceButtonToolTip));
                OnPropertyChanged(nameof(AdviceStatusText));
                OnPropertyChanged(nameof(AdviceStatusColor));
            }
        }

        public bool IsAdviceCustomized
        {
            get => _isAdviceCustomized;
            set
            {
                _isAdviceCustomized = value;
                OnPropertyChanged(nameof(IsAdviceCustomized));
                OnPropertyChanged(nameof(AdviceButtonText));
                OnPropertyChanged(nameof(AdviceButtonToolTip));
                OnPropertyChanged(nameof(AdviceStatusText));
                OnPropertyChanged(nameof(AdviceStatusColor));
            }
        }

        public bool HasAdviceNote => !string.IsNullOrWhiteSpace(AdviceNote);

        public string AdviceButtonText => HasAdviceNote ? "📝 Advice / Note" : "➕ Advice / Note (None)";

        public string AdviceButtonToolTip => HasAdviceNote
            ? $"Click to view, customize, or omit advice/note for this patient:\n\n{AdviceNote}"
            : "Click to add clinical advice or diagnostic note for this patient (or leave empty)";

        public string AdviceStatusText
        {
            get
            {
                if (IsAdviceCustomized && !HasAdviceNote)
                {
                    return "⚪ Note omitted for this report";
                }
                return "";
            }
        }

        public Brush AdviceStatusColor
        {
            get
            {
                return new SolidColorBrush(Color.FromRgb(156, 163, 175)); // Gray
            }
        }

        public void InitializeDefaultAdvice()
        {
            if (IsAdviceCustomized) return;

            var defaultNotes = Template?.Parameters?
                .Where(p => !string.IsNullOrWhiteSpace(p.Interpretation))
                .Select(p => p.Interpretation!.Trim())
                .Distinct()
                .ToList();

            if (defaultNotes != null && defaultNotes.Any())
            {
                _adviceNote = string.Join("\n\n", defaultNotes);
            }
            else if (!string.IsNullOrWhiteSpace(Template?.Comments))
            {
                _adviceNote = Template.Comments.Trim();
            }
            else
            {
                _adviceNote = "";
            }

            OnPropertyChanged(nameof(AdviceNote));
            OnPropertyChanged(nameof(HasAdviceNote));
            OnPropertyChanged(nameof(AdviceButtonText));
            OnPropertyChanged(nameof(AdviceButtonToolTip));
            OnPropertyChanged(nameof(AdviceStatusText));
            OnPropertyChanged(nameof(AdviceStatusColor));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public partial class TestEntryView : UserControl
    {
        private readonly TestService _testService = new();
        private readonly PdfReportService _pdfService = new();
        private Patient? _currentPatient;
        private int? _editingOrderId = null;

        public ObservableCollection<OrderedTestItemModel> OrderedTests { get; set; } = new();

        public Patient? CurrentPatient => _currentPatient;
        public string SamplingDateText => TxtSamplingDate?.Text ?? DateTime.Now.ToString("dd/MM/yyyy");
        public string ReportDateText => TxtReportDate?.Text ?? "Pending";
        public string ReferredByText => CmbReferredBy?.Text ?? "Self";
        public string? EditingOrderNo { get; private set; }
        public double CurrentSubtotal { get; private set; }
        public double CurrentDiscount { get; private set; }
        public double CurrentPaidAmount { get; private set; }

        public TestEntryView()
        {
            InitializeComponent();
            TxtSamplingDate.Text = DateTime.Now.ToString("dd/MM/yyyy");
            TxtReportDate.Text = "Pending";
            GridOrderedTests.ItemsSource = OrderedTests;
            ItemsOrderedTestParameters.ItemsSource = OrderedTests;
            LoadTemplates();
            Loaded += (s, e) => ApplyUserPermissions();
            ApplyUserPermissions();
        }

        public void ApplyUserPermissions()
        {
        }

        private void UpdatePatientBanner(Patient? patient, string? orderNo = null)
        {
            if (patient == null)
            {
                TxtPatientEmpty.Visibility = Visibility.Visible;
                PnlPatientDetails.Visibility = Visibility.Collapsed;
                BdrPatientOrderNo.Visibility = Visibility.Collapsed;
                return;
            }

            TxtPatientEmpty.Visibility = Visibility.Collapsed;
            PnlPatientDetails.Visibility = Visibility.Visible;

            TxtPatientName.Text = string.IsNullOrWhiteSpace(patient.Name) ? "Unknown Patient" : patient.Name.Trim();
            TxtPatientIdBadge.Text = $"ID: {(string.IsNullOrWhiteSpace(patient.PatientNo) ? "-" : patient.PatientNo.Trim())}";
            RunPatientRelation.Text = string.IsNullOrWhiteSpace(patient.RelationName) ? "-" : patient.RelationName.Trim();

            string ageDisplay = string.IsNullOrWhiteSpace(patient.Age) ? "-" : PdfReportService.FormatPatientAge(patient.Age);
            string genderDisplay = string.IsNullOrWhiteSpace(patient.Gender) ? "-" : patient.Gender.Trim();
            RunPatientAgeGender.Text = $"{ageDisplay} / {genderDisplay}";

            RunPatientPhone.Text = string.IsNullOrWhiteSpace(patient.Phone) ? "-" : patient.Phone.Trim();
            RunPatientCnic.Text = string.IsNullOrWhiteSpace(patient.Cnic) ? "-" : patient.Cnic.Trim();

            if (!string.IsNullOrWhiteSpace(orderNo))
            {
                RunPatientOrderNo.Text = orderNo.Trim();
                BdrPatientOrderNo.Visibility = Visibility.Visible;
            }
            else
            {
                BdrPatientOrderNo.Visibility = Visibility.Collapsed;
            }
        }

        public void ResetForm()
        {
            _currentPatient = null;
            _editingOrderId = null;
            EditingOrderNo = null;
            CurrentSubtotal = 0;
            CurrentDiscount = 0;
            CurrentPaidAmount = 0;
            OrderedTests.Clear();
            UpdatePatientBanner(null);
            TxtSamplingDate.Text = DateTime.Now.ToString("dd/MM/yyyy");
            TxtReportDate.Text = "Pending";
            CmbReferredBy.Text = "Self";
            TxtReportRemarks?.Clear();
            if (TxtSearchTest != null)
            {
                TxtSearchTest.Clear();
            }
            ApplyUserPermissions();
            RecalculateBilling();
        }

        private void BtnClearOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrderedTests.Any() || _currentPatient != null)
            {
                var result = MessageBox.Show(
                    "Are you sure you want to clear the form and start fresh?",
                    "Confirm Clear Form",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes) return;
            }

            ResetForm();
        }

        public void SetPatient(Patient patient)
        {
            _currentPatient = patient;
            _editingOrderId = null;
            EditingOrderNo = null;
            CurrentSubtotal = 0;
            CurrentDiscount = 0;
            CurrentPaidAmount = 0;
            OrderedTests.Clear();
            UpdatePatientBanner(patient);
            TxtSamplingDate.Text = DateTime.Now.ToString("dd/MM/yyyy");
            TxtReportDate.Text = "Pending";
            TxtReportRemarks?.Clear();
            CmbReferredBy.Text = "Self";
            ApplyUserPermissions();
            RecalculateBilling();
        }

        public void LoadExistingOrder(TestOrder order, Patient patient)
        {
            _currentPatient = patient;
            _editingOrderId = order.Id;
            UpdatePatientBanner(patient, order.OrderNo);

            TxtSamplingDate.Text = !string.IsNullOrWhiteSpace(order.SamplingDate)
                ? PdfReportService.FormatConsistentDate(order.SamplingDate)
                : DateTime.Now.ToString("dd/MM/yyyy");
            
            using var db = new PathoLabDbContext();
            var fullOrder = db.TestOrders.Include(o => o.Results).FirstOrDefault(o => o.Id == order.Id) ?? order;
            bool hasEnteredValues = fullOrder.Results.Any(r => !string.IsNullOrWhiteSpace(r.ResultValue));

            if (string.IsNullOrWhiteSpace(order.ReportDate) || order.ReportDate.Equals("Pending", StringComparison.OrdinalIgnoreCase) || order.ReportDate == order.SamplingDate)
            {
                TxtReportDate.Text = hasEnteredValues ? DateTime.Now.ToString("dd/MM/yyyy") : "Pending";
            }
            else
            {
                TxtReportDate.Text = PdfReportService.FormatConsistentDate(order.ReportDate);
            }

            CmbReferredBy.Text = order.ReferredBy ?? "Self";
            TxtReportRemarks.Text = fullOrder.Remarks ?? "";

            EditingOrderNo = order.OrderNo;
            CurrentSubtotal = order.Subtotal;
            CurrentDiscount = order.Discount;
            CurrentPaidAmount = order.PaidAmount;

            OrderedTests.Clear();
            var templateIds = fullOrder.Results.Select(r => r.TemplateId).Distinct().ToList();
            var dbTemplates = db.TestTemplates.Include(t => t.Parameters).Where(t => templateIds.Contains(t.Id)).ToList();
            var templates = templateIds.Select(id => dbTemplates.FirstOrDefault(dt => dt.Id == id)).Where(dt => dt != null).Cast<TestTemplate>().ToList();

            foreach (var t in templates)
            {
                var orderItem = new OrderedTestItemModel { Template = t };

                // Restore custom advice if previously saved in result's ExtraJson
                var firstRes = fullOrder.Results.FirstOrDefault(r => r.TemplateId == t.Id && !string.IsNullOrWhiteSpace(r.ExtraJson));
                if (firstRes != null)
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(firstRes.ExtraJson!);
                        if (doc.RootElement.TryGetProperty("IsCustomized", out var isCust) && isCust.GetBoolean())
                        {
                            orderItem.IsAdviceCustomized = true;
                            if (doc.RootElement.TryGetProperty("CustomAdvice", out var advProp))
                            {
                                orderItem.AdviceNote = advProp.GetString() ?? "";
                            }
                            else
                            {
                                orderItem.AdviceNote = "";
                            }
                        }
                    }
                    catch { }
                }

                if (!orderItem.IsAdviceCustomized)
                {
                    orderItem.InitializeDefaultAdvice();
                }

                foreach (var p in t.Parameters.OrderBy(p => p.ParamOrder))
                {
                    var existingRes = fullOrder.Results.FirstOrDefault(r => r.TemplateId == t.Id && (r.ParamId == p.Id || r.ParamName.Equals(p.ParamName, StringComparison.OrdinalIgnoreCase)))
                        ?? fullOrder.Results.FirstOrDefault(r => r.ParamName == p.ParamName || r.ParamId == p.Id);
                    var paramModel = new ParameterInputModel
                    {
                        Parameter = p,
                        ResultValue = existingRes?.ResultValue ?? ""
                    };
                    if (!string.IsNullOrWhiteSpace(existingRes?.Flag))
                    {
                        paramModel.Flag = existingRes.Flag;
                    }
                    else
                    {
                        paramModel.CalculateFlag();
                    }
                    orderItem.Parameters.Add(paramModel);
                }
                OrderedTests.Add(orderItem);
            }

            UpdateSequentialNumbers();
            RecalculateBilling();
        }

        private List<TestTemplate> _allTemplates = new();

        public void ReloadTemplates()
        {
            int? selectedId = (CmbTemplate.SelectedItem as TestTemplate)?.Id;
            _allTemplates = _testService.GetAllTemplates();

            string query = TxtSearchTest?.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(query))
            {
                if (TxtSearchTestPlaceholder != null) TxtSearchTestPlaceholder.Visibility = Visibility.Visible;
                CmbTemplate.ItemsSource = _allTemplates;
                if (selectedId.HasValue)
                {
                    CmbTemplate.SelectedItem = _allTemplates.FirstOrDefault(t => t.Id == selectedId.Value);
                }
                if (CmbTemplate.SelectedItem == null && _allTemplates.Any())
                {
                    CmbTemplate.SelectedIndex = 0;
                }
            }
            else
            {
                if (TxtSearchTestPlaceholder != null) TxtSearchTestPlaceholder.Visibility = Visibility.Collapsed;
                var filtered = _allTemplates
                    .Where(t => t.TestCode.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                t.TestName.Contains(query, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                CmbTemplate.ItemsSource = filtered;
                if (selectedId.HasValue)
                {
                    CmbTemplate.SelectedItem = filtered.FirstOrDefault(t => t.Id == selectedId.Value);
                }
                if (CmbTemplate.SelectedItem == null && filtered.Any())
                {
                    CmbTemplate.SelectedIndex = 0;
                }
            }
        }

        private void LoadTemplates()
        {
            ReloadTemplates();
        }

        private void TxtSearchTest_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = TxtSearchTest?.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(query))
            {
                if (TxtSearchTestPlaceholder != null) TxtSearchTestPlaceholder.Visibility = Visibility.Visible;
                CmbTemplate.ItemsSource = _allTemplates;
                if (_allTemplates.Any()) CmbTemplate.SelectedIndex = 0;
            }
            else
            {
                if (TxtSearchTestPlaceholder != null) TxtSearchTestPlaceholder.Visibility = Visibility.Collapsed;
                var filtered = _allTemplates
                    .Where(t => t.TestCode.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                t.TestName.Contains(query, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                CmbTemplate.ItemsSource = filtered;
                if (filtered.Any())
                {
                    CmbTemplate.SelectedIndex = 0;
                }
            }
        }

        private void TxtSearchTest_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                BtnAddTestToOrder_Click(sender, e);
                TxtSearchTest.Clear();
            }
        }

        private void BtnAddTestToOrder_Click(object sender, RoutedEventArgs e)
        {
            if (CmbTemplate.SelectedItem is TestTemplate template)
            {
                // Check if already added
                if (OrderedTests.Any(t => t.Template.Id == template.Id))
                {
                    MessageBox.Show($"Test '{template.TestName}' is already added to this order.", "Already Added", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Load full template with parameters
                var fullTemplate = _testService.GetTemplateById(template.Id) ?? template;

                var orderItem = new OrderedTestItemModel
                {
                    Template = fullTemplate
                };

                foreach (var p in fullTemplate.Parameters.OrderBy(p => p.ParamOrder))
                {
                    var paramModel = new ParameterInputModel
                    {
                        Parameter = p,
                        ResultValue = "" // Empty by default upon booking!
                    };
                    paramModel.CalculateFlag();
                    orderItem.Parameters.Add(paramModel);
                }

                OrderedTests.Add(orderItem);
                orderItem.InitializeDefaultAdvice();
                UpdateSequentialNumbers();
                RecalculateBilling();
            }
        }

        private void BtnRemoveOrderedTest_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is OrderedTestItemModel item)
            {
                OrderedTests.Remove(item);
                UpdateSequentialNumbers();
                RecalculateBilling();
            }
        }

        private void UpdateSequentialNumbers()
        {
            for (int i = 0; i < OrderedTests.Count; i++)
            {
                OrderedTests[i].SequentialNumber = i + 1;
            }
        }

        private void BtnClearRemarks_Click(object sender, RoutedEventArgs e)
        {
            if (TxtReportRemarks != null)
            {
                TxtReportRemarks.Clear();
            }
        }

        private void BtnInsertSampleRemarks_Click(object sender, RoutedEventArgs e)
        {
            if (TxtReportRemarks != null)
            {
                TxtReportRemarks.Text = "Results must be clinically correlated with patient clinical profile, medications, and physical examination.";
            }
        }

        private void BtnTestAdviceNote_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is OrderedTestItemModel orderItem)
            {
                string testName = orderItem.CleanName;
                string currentNote = orderItem.AdviceNote ?? "";

                var dialog = new ClinicalInterpretationDialog(
                    orderItem.Template.TestCode,
                    testName,
                    "Patient Clinical Advice / Note",
                    currentNote,
                    "Patient Advice / Clinical Note")
                {
                    Owner = Window.GetWindow(this)
                };

                if (dialog.ShowDialog() == true)
                {
                    orderItem.AdviceNote = dialog.InterpretationText;
                    orderItem.IsAdviceCustomized = true;
                }
            }
        }

        private void AlphaOnly_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, @"^[a-zA-Z\s./]+$");
        }

        private void NumericDecimalOnly_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, @"^[0-9.]+$");
        }

        private void Billing_TextChanged(object sender, TextChangedEventArgs e)
        {
            RecalculateBilling();
        }
        private void RecalculateBilling()
        {
            CurrentSubtotal = OrderedTests.Sum(t => t.Price);
        }

        public (TestOrder order, List<TestTemplate> templates, List<TestResult> results) SaveOrderWithBilling(double subtotal, double discount, double paid)
        {
            CurrentSubtotal = subtotal;
            CurrentDiscount = discount;
            CurrentPaidAmount = paid;
            return SaveOrderInternal(subtotal, discount, paid);
        }

        private (TestOrder order, List<TestTemplate> templates, List<TestResult> results) SaveOrder()
        {
            CurrentSubtotal = OrderedTests.Sum(t => t.Price);
            return SaveOrderInternal(CurrentSubtotal, CurrentDiscount, CurrentPaidAmount);
        }

        private (TestOrder order, List<TestTemplate> templates, List<TestResult> results) SaveOrderInternal(double subtotal, double discount, double paid)
        {

            // Determine effective report date based on entered results
            bool hasEnteredResults = OrderedTests.Any(ot => ot.Parameters.Any(p => !string.IsNullOrWhiteSpace(p.ResultValue)));
            string effectiveReportDate;
            if (hasEnteredResults)
            {
                if (string.IsNullOrWhiteSpace(TxtReportDate.Text) || 
                    TxtReportDate.Text.Equals("Pending", StringComparison.OrdinalIgnoreCase) || 
                    TxtReportDate.Text == TxtSamplingDate.Text)
                {
                    effectiveReportDate = DateTime.Now.ToString("dd/MM/yyyy");
                    TxtReportDate.Text = effectiveReportDate;
                }
                else
                {
                    effectiveReportDate = PdfReportService.FormatConsistentDate(TxtReportDate.Text);
                }
            }
            else
            {
                effectiveReportDate = (string.IsNullOrWhiteSpace(TxtReportDate.Text) || TxtReportDate.Text == TxtSamplingDate.Text)
                    ? "Pending"
                    : TxtReportDate.Text;
            }

            string samplingDateVal = PdfReportService.FormatConsistentDate(TxtSamplingDate.Text);
            string remarksVal = TxtReportRemarks?.Text ?? "";

            // Persist any custom entered Result / Flag values (numeric, alphabetical, or alphanumeric) into 10-value memory
            foreach (var ot in OrderedTests)
            {
                foreach (var p in ot.Parameters)
                {
                    if (!string.IsNullOrWhiteSpace(p.ResultValue) && p.ResultValue.Trim() != "-")
                    {
                        var existing = p.SuggestedNormalValues.FirstOrDefault(x => x.Text.Equals(p.ResultValue.Trim(), StringComparison.OrdinalIgnoreCase));
                        if (existing == null || existing.IsCustom)
                        {
                            p.SaveCustomOption(p.ResultValue.Trim());
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(p.Flag) && p.Flag.Trim() != "-" &&
                        !ParameterInputModel.AvailableFlags.Contains(p.Flag.Trim(), StringComparer.OrdinalIgnoreCase))
                    {
                        TestService.SaveCustomOptionForParameter(TestService.MemoryKeyFlag, p.Flag.Trim());
                        p.RefreshFlagOptions();
                    }
                }
            }

            // If updating an existing order
            if (_editingOrderId.HasValue && _editingOrderId.Value > 0)
            {
                using var db = new PathoLabDbContext();
                var order = db.TestOrders.Include(o => o.Results).FirstOrDefault(o => o.Id == _editingOrderId.Value);
                if (order != null)
                {
                    order.SamplingDate = samplingDateVal;
                    order.ReportDate = effectiveReportDate;
                    order.ReferredBy = CmbReferredBy.Text;
                    order.Remarks = remarksVal;
                    order.Subtotal = subtotal;
                    order.Discount = discount;
                    order.NetTotal = Math.Max(0, subtotal - discount);
                    order.PaidAmount = paid;
                    order.BalanceDue = Math.Max(0, order.NetTotal - paid);

                    // Remove results of tests that were deleted from the order
                    var currentTemplateIds = OrderedTests.Select(ot => ot.Template.Id).ToHashSet();
                    var resultsToRemove = order.Results.Where(r => !currentTemplateIds.Contains(r.TemplateId)).ToList();
                    if (resultsToRemove.Any())
                    {
                        db.TestResults.RemoveRange(resultsToRemove);
                    }

                    // Update existing results or add new
                    foreach (var ot in OrderedTests)
                    {
                        bool isFirstParam = true;
                        foreach (var p in ot.Parameters)
                        {
                            var existingRes = order.Results.FirstOrDefault(r => r.TemplateId == ot.Template.Id && (r.ParamId == p.Parameter.Id || r.ParamName.Equals(p.ParamName, StringComparison.OrdinalIgnoreCase)))
                                ?? order.Results.FirstOrDefault(r => r.ParamName == p.ParamName || r.ParamId == p.Parameter.Id);
                            if (existingRes != null)
                            {
                                existingRes.ParamId = p.Parameter.Id;
                                existingRes.ParamName = p.Parameter.ParamName;
                                existingRes.Unit = p.Parameter.Unit;
                                existingRes.NormalRange = p.Parameter.NormalRange;
                                existingRes.ResultValue = p.ResultValue;
                                existingRes.Flag = p.Flag;
                                if (isFirstParam && ot.IsAdviceCustomized)
                                {
                                    existingRes.ExtraJson = JsonSerializer.Serialize(new
                                    {
                                        CustomAdvice = ot.AdviceNote ?? "",
                                        IsCustomized = true
                                    });
                                }
                            }
                            else
                            {
                                var newRes = new TestResult
                                {
                                    TemplateId = ot.Template.Id,
                                    ParamId = p.Parameter.Id,
                                    ParamName = p.Parameter.ParamName,
                                    ResultValue = p.ResultValue,
                                    Unit = p.Parameter.Unit,
                                    NormalRange = p.Parameter.NormalRange,
                                    Flag = p.Flag
                                };
                                if (isFirstParam && ot.IsAdviceCustomized)
                                {
                                    newRes.ExtraJson = JsonSerializer.Serialize(new
                                    {
                                        CustomAdvice = ot.AdviceNote ?? "",
                                        IsCustomized = true
                                    });
                                }
                                order.Results.Add(newRes);
                            }
                            isFirstParam = false;
                        }
                    }
                    db.SaveChanges();
                    var templateList = OrderedTests.Select(o => o.Template).ToList();
                    return (order, templateList, order.Results.ToList());
                }
            }

            // Otherwise create brand new order
            var testData = new List<(TestTemplate template, List<(TestParameter param, string val, string flag)> parameters)>();
            var customAdviceDict = new Dictionary<int, string>();

            foreach (var ot in OrderedTests)
            {
                var paramList = ot.Parameters.Select(p => (p.Parameter, p.ResultValue ?? "", p.Flag)).ToList();
                testData.Add((ot.Template, paramList));

                if (ot.IsAdviceCustomized)
                {
                    customAdviceDict[ot.Template.Id] = JsonSerializer.Serialize(new
                    {
                        CustomAdvice = ot.AdviceNote ?? "",
                        IsCustomized = true
                    });
                }
            }

            string username = AuthService.CurrentUser?.FullName ?? "Staff Operator";

            var newOrder = _testService.CreateMultiTestOrder(
                _currentPatient!.Id,
                testData,
                samplingDateVal,
                effectiveReportDate,
                CmbReferredBy.Text,
                subtotal,
                discount,
                paid,
                username,
                customAdviceDict,
                remarksVal
            );

            _editingOrderId = newOrder.Id;
            EditingOrderNo = newOrder.OrderNo;

            using (var db = new PathoLabDbContext())
            {
                var results = db.TestResults.Where(r => r.OrderId == newOrder.Id).ToList();
                var templates = OrderedTests.Select(o => o.Template).ToList();
                return (newOrder, templates, results);
            }
        }

        private void BtnSaveResults_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPatient == null)
            {
                MessageBox.Show("Please select a patient from the Patients Registry first.", "Patient Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!OrderedTests.Any())
            {
                MessageBox.Show("Please add at least one test to the order.", "Tests Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var (order, templates, results) = SaveOrder();
                UpdatePatientBanner(_currentPatient, order.OrderNo);

                MessageBox.Show(
                    $"Test Order #{order.OrderNo} and all {results.Count} parameter result values have been saved successfully to the database!",
                    "Saved Successfully",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving test results: {ex.Message}", "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnBookOrder_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPatient == null)
            {
                MessageBox.Show("Please select a patient from the Patients Registry first.", "Patient Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!OrderedTests.Any())
            {
                MessageBox.Show("Please add at least one test to the order.", "Tests Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var (order, templates, results) = SaveOrder();
                UpdatePatientBanner(_currentPatient, order.OrderNo);

                MessageBox.Show(
                    $"Test Order #{order.OrderNo} booked successfully for patient {_currentPatient.Name}!\n\n• Tests Booked: {templates.Count}\n• Net Total: PKR {order.NetTotal:N2}\n• Amount Paid: PKR {order.PaidAmount:N2}\n• Balance Due: PKR {order.BalanceDue:N2}",
                    "Test Order Booked",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error booking test order: {ex.Message}", "Booking Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnProceedToReceipt_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPatient == null)
            {
                MessageBox.Show("Please select a patient from the Patients Registry first.", "Patient Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!OrderedTests.Any())
            {
                MessageBox.Show("Please add at least one test to the order.", "Tests Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            (Window.GetWindow(this) as MainWindow)?.SwitchPage(5);
        }

        public void GenerateReceiptForCurrentOrder()
        {
            (Window.GetWindow(this) as MainWindow)?.SwitchPage(5);
        }

        private void ItemsOrderedTestParameters_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Down || e.Key == Key.Up)
            {
                var focused = Keyboard.FocusedElement as DependencyObject;
                var combo = focused != null ? FindVisualParent<ComboBox>(focused) : null;
                if (combo == null && focused is ComboBox cb) combo = cb;
                if (combo != null && combo.Tag?.ToString() == "ResultBox")
                {
                    e.Handled = true;
                    CommitResultComboMemory(combo);
                    combo.IsDropDownOpen = false;
                    MoveResultCombo(combo, forward: e.Key == Key.Down);
                    return;
                }
                if (combo != null && combo.Tag?.ToString() == "FlagCombo")
                {
                    e.Handled = true;
                    CommitFlagComboMemory(combo);
                    combo.IsDropDownOpen = false;
                    MoveFlagCombo(combo, forward: e.Key == Key.Down);
                    return;
                }
            }
        }

        private void ResultDataGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Down || e.Key == Key.Up)
            {
                var focused = Keyboard.FocusedElement as DependencyObject;
                var combo = focused != null ? FindVisualParent<ComboBox>(focused) : null;
                if (combo == null && focused is ComboBox cb) combo = cb;
                if (combo != null && combo.Tag?.ToString() == "ResultBox")
                {
                    e.Handled = true;
                    CommitResultComboMemory(combo);
                    combo.IsDropDownOpen = false;
                    MoveResultCombo(combo, forward: e.Key == Key.Down);
                    return;
                }
            }
        }

        private void CommitResultComboMemory(ComboBox combo)
        {
            if (combo.DataContext is not ParameterInputModel model) return;
            string? typedText = combo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(typedText) || typedText == "-") return;

            var existing = model.SuggestedNormalValues.FirstOrDefault(x => x.Text.Equals(typedText, StringComparison.OrdinalIgnoreCase));
            if (existing == null || existing.IsCustom)
            {
                model.SaveCustomOption(typedText);
            }
        }

        private void CommitFlagComboMemory(ComboBox combo)
        {
            string? typedFlag = combo.Text?.Trim();
            if (string.IsNullOrWhiteSpace(typedFlag) || typedFlag == "-") return;

            if (!ParameterInputModel.AvailableFlags.Contains(typedFlag, StringComparer.OrdinalIgnoreCase))
            {
                TestService.SaveCustomOptionForParameter(TestService.MemoryKeyFlag, typedFlag);
                foreach (var p in OrderedTests.SelectMany(t => t.Parameters))
                {
                    p.RefreshFlagOptions();
                }
            }
        }

        private void ResultValue_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is ComboBox combo)
            {
                CommitResultComboMemory(combo);
            }
        }

        private void FlagCombo_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is ComboBox combo)
            {
                CommitFlagComboMemory(combo);
            }
        }

        private void ResultValue_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            ComboBox? currentCombo = sender as ComboBox;
            if (currentCombo == null && sender is FrameworkElement fe)
            {
                currentCombo = FindVisualParent<ComboBox>(fe) ?? fe.TemplatedParent as ComboBox;
            }
            if (currentCombo == null) return;

            if (e.Key == Key.Down || e.Key == Key.Up)
            {
                e.Handled = true;
                CommitResultComboMemory(currentCombo);
                currentCombo.IsDropDownOpen = false;
                MoveResultCombo(currentCombo, forward: e.Key == Key.Down);
                return;
            }
            else if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (currentCombo.DataContext is ParameterInputModel model)
                {
                    string? typedText = currentCombo.Text?.Trim();

                    // Save any entered value (numeric, alphabetical, or alphanumeric) into the 10-value memory
                    CommitResultComboMemory(currentCombo);

                    if (!currentCombo.IsDropDownOpen)
                    {
                        currentCombo.IsDropDownOpen = true;
                        if (currentCombo.Items.Count > 0)
                        {
                            int matchIdx = -1;
                            for (int i = 0; i < model.SuggestedNormalValues.Count; i++)
                            {
                                if (model.SuggestedNormalValues[i].Text.Equals(typedText, StringComparison.OrdinalIgnoreCase))
                                {
                                    matchIdx = i;
                                    break;
                                }
                            }
                            currentCombo.SelectedIndex = matchIdx >= 0 ? matchIdx : 0;
                        }
                    }
                    else
                    {
                        // Dropdown is open: cycle to next option
                        if (currentCombo.Items.Count > 0)
                        {
                            int nextIndex = (currentCombo.SelectedIndex + 1) % currentCombo.Items.Count;
                            currentCombo.SelectedIndex = nextIndex;
                            if (currentCombo.SelectedItem is DropdownOptionItem nextItem)
                            {
                                currentCombo.Text = nextItem.Text;
                                var tb = currentCombo.Template?.FindName("PART_EditableTextBox", currentCombo) as TextBox;
                                tb?.SelectAll();
                            }
                        }
                    }
                }
                return;
            }
            else if (e.Key == Key.Right)
            {
                var textBox = currentCombo.Template?.FindName("PART_EditableTextBox", currentCombo) as TextBox;
                if (textBox == null || textBox.SelectionLength == textBox.Text.Length || textBox.CaretIndex >= textBox.Text.Length)
                {
                    CommitResultComboMemory(currentCombo);
                    var row = FindParentRow(currentCombo);
                    if (row != null)
                    {
                        var flagCombo = FindVisualChildren<ComboBox>(row).FirstOrDefault(cb => cb.Tag?.ToString() == "FlagCombo");
                        if (flagCombo != null)
                        {
                            e.Handled = true;
                            flagCombo.Focus();
                        }
                    }
                }
            }
        }

        private void BtnRemoveCustomOption_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            if (sender is FrameworkElement fe && fe.DataContext is DropdownOptionItem opt)
            {
                opt.ParentModel?.DeleteCustomOption(opt.Text);
            }
        }

        private void BtnRemoveCustomOption_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is FrameworkElement fe && fe.DataContext is DropdownOptionItem opt)
            {
                opt.ParentModel?.DeleteCustomOption(opt.Text);
            }
        }

        private void FlagCombo_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not ComboBox currentCombo) return;

            if (e.Key == Key.Down)
            {
                e.Handled = true;
                CommitFlagComboMemory(currentCombo);
                currentCombo.IsDropDownOpen = false;
                MoveFlagCombo(currentCombo, forward: true);
                return;
            }
            else if (e.Key == Key.Up)
            {
                e.Handled = true;
                CommitFlagComboMemory(currentCombo);
                currentCombo.IsDropDownOpen = false;
                MoveFlagCombo(currentCombo, forward: false);
                return;
            }
            else if (e.Key == Key.Enter)
            {
                e.Handled = true;
                CommitFlagComboMemory(currentCombo);
                if (!currentCombo.IsDropDownOpen)
                {
                    currentCombo.IsDropDownOpen = true;
                }
                else if (currentCombo.Items.Count > 0)
                {
                    int nextIndex = (currentCombo.SelectedIndex + 1) % currentCombo.Items.Count;
                    currentCombo.SelectedIndex = nextIndex;
                }
                return;
            }
            else if (e.Key == Key.Left)
            {
                var textBox = currentCombo.Template?.FindName("PART_EditableTextBox", currentCombo) as TextBox;
                if (textBox == null || textBox.SelectionLength == textBox.Text.Length || textBox.CaretIndex == 0)
                {
                    CommitFlagComboMemory(currentCombo);
                    var row = FindParentRow(currentCombo);
                    if (row != null)
                    {
                        var resultCombo = FindVisualChildren<ComboBox>(row).FirstOrDefault(cb => cb.Tag?.ToString() == "ResultBox");
                        if (resultCombo != null)
                        {
                            e.Handled = true;
                            resultCombo.Focus();
                            var rtb = resultCombo.Template?.FindName("PART_EditableTextBox", resultCombo) as TextBox;
                            rtb?.SelectAll();
                        }
                    }
                }
            }
        }

        private void MoveResultCombo(ComboBox currentCombo, bool forward)
        {
            if (currentCombo.DataContext is not ParameterInputModel currentModel) return;

            var allParams = OrderedTests.SelectMany(t => t.Parameters).ToList();
            if (allParams.Count <= 1) return;

            int currentIndex = allParams.IndexOf(currentModel);
            if (currentIndex < 0) return;

            int targetIndex = forward ? currentIndex + 1 : currentIndex - 1;
            if (targetIndex >= allParams.Count) targetIndex = 0;
            else if (targetIndex < 0) targetIndex = allParams.Count - 1;

            var targetModel = allParams[targetIndex];

            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, new Action(() =>
            {
                var allCombos = FindVisualChildren<ComboBox>(ItemsOrderedTestParameters)
                    .Where(cb => cb.Tag?.ToString() == "ResultBox")
                    .ToList();

                var targetCombo = allCombos.FirstOrDefault(cb => cb.DataContext == targetModel);
                if (targetCombo != null)
                {
                    targetCombo.BringIntoView();
                    targetCombo.Focus();

                    var textBox = targetCombo.Template?.FindName("PART_EditableTextBox", targetCombo) as TextBox;
                    if (textBox != null)
                    {
                        textBox.Focus();
                        Keyboard.Focus(textBox);
                        textBox.SelectAll();
                    }
                    else
                    {
                        Keyboard.Focus(targetCombo);
                    }
                }
            }));
        }

        private static T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject? parent = child;
            while (parent != null)
            {
                if (parent is T typedParent) return typedParent;
                parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
            }
            return null;
        }

        private void MoveFlagCombo(ComboBox currentCombo, bool forward)
        {
            var allCombos = FindVisualChildren<ComboBox>(ItemsOrderedTestParameters)
                .Where(cb => cb.Tag?.ToString() == "FlagCombo")
                .ToList();

            if (allCombos.Count == 0) return;

            int currentIndex = allCombos.IndexOf(currentCombo);
            if (currentIndex >= 0)
            {
                int targetIndex = forward ? currentIndex + 1 : currentIndex - 1;
                if (targetIndex >= allCombos.Count) targetIndex = 0;
                else if (targetIndex < 0) targetIndex = allCombos.Count - 1;

                var targetCombo = allCombos[targetIndex];
                targetCombo.BringIntoView();
                targetCombo.Focus();
            }
        }

        private static DataGridRow? FindParentRow(DependencyObject child)
        {
            DependencyObject? parent = child;
            while (parent != null && !(parent is DataGridRow))
            {
                parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
            }
            return parent as DataGridRow;
        }

        private static IEnumerable<T> FindVisualChildren<T>(DependencyObject depObj) where T : DependencyObject
        {
            if (depObj == null) yield break;

            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(depObj); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(depObj, i);
                if (child is T t)
                {
                    yield return t;
                }

                foreach (var childOfChild in FindVisualChildren<T>(child))
                {
                    yield return childOfChild;
                }
            }
        }

        private void GenerateAndPromptReport(bool isLetterhead)
        {
            if (_currentPatient == null)
            {
                MessageBox.Show("Please select a patient from the Patients Registry first.", "Patient Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!OrderedTests.Any())
            {
                MessageBox.Show("Please add at least one test to the order.", "Tests Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var (order, templates, results) = SaveOrder();

                string reportsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reports");
                Directory.CreateDirectory(reportsDir);

                string safePatientNo = string.IsNullOrWhiteSpace(_currentPatient.PatientNo) ? "Patient" : _currentPatient.PatientNo;
                string prefix = isLetterhead ? "Report_Letterhead" : "Report";
                string fileName = $"{prefix}_{safePatientNo}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string pdfPath = Path.Combine(reportsDir, fileName);

                using var db = new PathoLabDbContext();
                var lab = db.LabSettings.First();
                var prefs = PrintPreferencesService.Load();
                bool initUseCustom825 = prefs.PaperSize.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) ||
                                        prefs.PaperSize.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                bool initFullPage = prefs.FullPageStretch;

                _pdfService.GenerateMultiTestReportPdf(order, _currentPatient, templates, results, lab, pdfPath, letterheadOnly: isLetterhead, fullPageZeroMargin: initFullPage, useClient85x115: initUseCustom825, paperSize: prefs.PaperSize);

                var promptDialog = new ReportActionDialog
                {
                    Owner = Window.GetWindow(this)
                };
                bool hasLetterhead = !isLetterhead;
                promptDialog.SetRegenerateCallback(
                    (paper, fullPage) =>
                    {
                        bool useCustom = paper.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) || paper.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                        _pdfService.GenerateMultiTestReportPdf(order, _currentPatient, templates, results, lab, pdfPath, letterheadOnly: isLetterhead, fullPageZeroMargin: fullPage, useClient85x115: useCustom, paperSize: paper);
                        return pdfPath;
                    },
                    (paper, fullPage, dpi) =>
                    {
                        bool useCustom = paper.Equals("8.25x11.5", StringComparison.OrdinalIgnoreCase) || paper.Equals("8.5x11.5", StringComparison.OrdinalIgnoreCase);
                        var doc = _pdfService.BuildReportDocument(order, _currentPatient, templates, results, lab, letterheadOnly: isLetterhead, fullPageZeroMargin: fullPage, useClient85x115: useCustom, paperSize: paper);
                        return _pdfService.RenderDocumentImages(doc, dpi);
                    },
                    prefs.PaperSize,
                    initFullPage);
                promptDialog.SetReport(pdfPath, _currentPatient.Name, _currentPatient.PatientNo, order.OrderNo, hasLetterhead);
                promptDialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating report: {ex.Message}", "Report Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnReportLetterhead_Click(object sender, RoutedEventArgs e)
        {
            GenerateAndPromptReport(isLetterhead: true);
        }

        private void BtnReport_Click(object sender, RoutedEventArgs e)
        {
            GenerateAndPromptReport(isLetterhead: false);
        }
    }
}
