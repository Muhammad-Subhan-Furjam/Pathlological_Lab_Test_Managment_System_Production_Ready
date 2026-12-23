using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PathoLabProCSharp.Models;
using PathoLabProCSharp.Services;

namespace PathoLabProCSharp.Views
{
    public partial class AdminTestManagerView : UserControl
    {
        private readonly TestService _testService = new();
        private TestTemplate? _currentTemplate;
        private List<TestTemplate> _allTemplates = new();
        private TestParameter? _draggedParam;
        private Point _dragStartPoint;

        public event Action? TemplatesChanged;

        public ObservableCollection<TestParameter> CurrentParameters { get; set; } = new();
        public ObservableCollection<string> ParameterNameMemory { get; } = new();
        public ObservableCollection<string> NormalRangeMemory { get; } = new();
        public ObservableCollection<string> UnitMemory { get; } = new();

        public AdminTestManagerView()
        {
            InitializeComponent();
            GridParameters.ItemsSource = CurrentParameters;
            ReloadFieldMemory();
            LoadTemplates();
            ResetEditor();
        }

        private void ReloadFieldMemory()
        {
            SyncCollectionFromList(ParameterNameMemory, TestService.GetCustomOptionsForParameter(TestService.MemoryKeyParameterName));
            SyncCollectionFromList(NormalRangeMemory, TestService.GetCustomOptionsForParameter(TestService.MemoryKeyNormalRange));
            SyncCollectionFromList(UnitMemory, TestService.GetCustomOptionsForParameter(TestService.MemoryKeyUnit));
        }

        private static void SyncCollectionFromList(ObservableCollection<string> target, List<string> items)
        {
            for (int i = target.Count - 1; i >= 0; i--)
            {
                if (!items.Any(x => x.Equals(target[i], StringComparison.OrdinalIgnoreCase)))
                    target.RemoveAt(i);
            }
            for (int i = 0; i < items.Count; i++)
            {
                string val = items[i];
                int existingIdx = -1;
                for (int j = 0; j < target.Count; j++)
                {
                    if (target[j].Equals(val, StringComparison.OrdinalIgnoreCase)) { existingIdx = j; break; }
                }
                if (existingIdx < 0)
                    target.Insert(Math.Min(i, target.Count), val);
                else if (existingIdx != i && i < target.Count)
                    target.Move(existingIdx, i);
            }
        }

        private void RememberFieldValue(ObservableCollection<string> target, string memoryKey, string? rawValue)
        {
            if (string.IsNullOrWhiteSpace(rawValue)) return;
            string clean = rawValue.Trim();
            if (clean == "-" || clean.Equals("Result", StringComparison.OrdinalIgnoreCase) || clean.Equals("Parameter", StringComparison.OrdinalIgnoreCase))
                return;

            TestService.SaveCustomOptionForParameter(memoryKey, clean);
            int existingIdx = -1;
            for (int i = 0; i < target.Count; i++)
            {
                if (target[i].Equals(clean, StringComparison.OrdinalIgnoreCase)) { existingIdx = i; break; }
            }
            if (existingIdx > 0)
                target.Move(existingIdx, 0);
            else if (existingIdx < 0)
                target.Insert(0, clean);

            while (target.Count > TestService.MaxMemoryItems)
                target.RemoveAt(target.Count - 1);
        }

        private void ParamFieldCombo_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is ComboBox combo)
            {
                CommitParamComboMemory(combo);
            }
        }

        private void ParamFieldCombo_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && sender is ComboBox combo)
            {
                CommitParamComboMemory(combo);
            }
        }

        private void CommitParamComboMemory(ComboBox combo)
        {
            string tag = combo.Tag?.ToString() ?? "";
            string typed = combo.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(typed)) return;

            if (tag == "NormalRangeCombo")
            {
                if (combo.DataContext is TestParameter param && TryParseAndFormatRange(typed, out string formatted, out double min, out double max))
                {
                    typed = formatted;
                    param.NormalRange = formatted;
                    param.MinVal = min;
                    param.MaxVal = max;
                    if (!string.Equals(combo.Text, formatted, StringComparison.Ordinal))
                        combo.Text = formatted;
                }
                RememberFieldValue(NormalRangeMemory, TestService.MemoryKeyNormalRange, typed);
            }
            else if (tag == "ParamNameCombo")
            {
                RememberFieldValue(ParameterNameMemory, TestService.MemoryKeyParameterName, typed);
            }
            else if (tag == "UnitCombo")
            {
                RememberFieldValue(UnitMemory, TestService.MemoryKeyUnit, typed);
            }
        }

        private void LoadTemplates()
        {
            _allTemplates = _testService.GetAllTemplates();
            LoadDepartments();
            ApplyFilter();
        }

        private void LoadDepartments()
        {
            if (CmbDepartment == null) return;
            string currentText = CmbDepartment.Text;
            var depts = _allTemplates
                .Select(t => t.Department?.Trim())
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Select(d => d!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(d => d)
                .ToList();

            if (!depts.Any())
            {
                depts = new List<string>
                {
                    "Department of Chemical Pathology",
                    "Department of Hematology",
                    "Department of Microbiology",
                    "Department of Immunology",
                    "Clinical Biochemistry",
                    "Clinical Pathology",
                    "Molecular Biology",
                    "Special Chemistry"
                };
            }

            CmbDepartment.ItemsSource = depts;
            if (!string.IsNullOrWhiteSpace(currentText))
            {
                CmbDepartment.Text = currentText;
            }
        }

        private void ApplyFilter()
        {
            string query = TxtSearchTemplate?.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(query))
            {
                GridTemplates.ItemsSource = _allTemplates;
                if (TxtSearchPlaceholder != null) TxtSearchPlaceholder.Visibility = Visibility.Visible;
            }
            else
            {
                if (TxtSearchPlaceholder != null) TxtSearchPlaceholder.Visibility = Visibility.Collapsed;
                GridTemplates.ItemsSource = _allTemplates
                    .Where(t => t.TestCode.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                t.TestName.Contains(query, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
        }

        private void TxtSearchTemplate_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void GridTemplates_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TxtTestCode == null || TxtTestName == null || TxtPrice == null || CurrentParameters == null) return;

            TestTemplate? selected = GridTemplates.SelectedItem as TestTemplate;
            if (selected == null && e.AddedItems.Count > 0)
            {
                selected = e.AddedItems[0] as TestTemplate;
            }

            if (selected != null)
            {
                LoadTemplateIntoEditor(selected.Id);
            }
        }

        private void GridTemplates_PreviewMouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (GridTemplates.SelectedItem is TestTemplate t)
            {
                LoadTemplateIntoEditor(t.Id);
            }
        }

        private void LoadTemplateIntoEditor(int templateId)
        {
            _currentTemplate = _testService.GetTemplateById(templateId);
            if (_currentTemplate != null)
            {
                if (TxtEditorTitle != null)
                    TxtEditorTitle.Text = $"⚙️ Edit Test #{_currentTemplate.TestCode}: {_currentTemplate.TestName}";

                if (BtnSaveTest != null)
                    BtnSaveTest.Content = "💾 Update Test & Parameters";

                if (BtnDeleteTest != null)
                    BtnDeleteTest.Visibility = Visibility.Visible;

                TxtTestCode.Text = _currentTemplate.TestCode;
                TxtTestName.Text = _currentTemplate.TestName;
                if (CmbDepartment != null)
                {
                    CmbDepartment.Text = _currentTemplate.Department ?? "";
                }
                TxtPrice.Text = _currentTemplate.Price.ToString("F0");

                CurrentParameters.Clear();
                int pNum = 1;
                foreach (var p in _currentTemplate.Parameters)
                {
                    CurrentParameters.Add(new TestParameter
                    {
                        Id = p.Id,
                        TemplateId = p.TemplateId,
                        ParamCode = p.ParamCode,
                        ParamName = p.ParamName,
                        NormalRange = p.NormalRange,
                        MinVal = p.MinVal,
                        MaxVal = p.MaxVal,
                        Unit = p.Unit,
                        DefaultVal = p.DefaultVal,
                        Interpretation = p.Interpretation,
                        ParamOrder = pNum++
                    });
                }
            }
        }

        private void BtnExportCatalogExcel_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"PashaLab_Official_Rate_And_Reference_List_{DateTime.Now:yyyyMMdd}.xlsx",
                Filter = "Excel Workbook (*.xlsx)|*.xlsx"
            };

            if (dialog.ShowDialog() == true)
            {
                var excelService = new ExcelExportService();
                excelService.ExportRateListToExcel(dialog.FileName);
                MessageBox.Show($"Master Test Catalog & Reference Values Excel sheet saved successfully to:\n{dialog.FileName}", "Excel Catalog Exported", MessageBoxButton.OK, MessageBoxImage.Information);
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true }); } catch { }
            }
        }

        private void BtnExportCatalogPdf_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"PashaLab_Master_Test_Catalog_{DateTime.Now:yyyyMMdd}.pdf",
                Filter = "PDF Files (*.pdf)|*.pdf"
            };

            if (dialog.ShowDialog() == true)
            {
                var pdfService = new PdfReportService();
                pdfService.GenerateTestCatalogPdf(dialog.FileName);
                MessageBox.Show($"Master Test Catalog PDF saved successfully to:\n{dialog.FileName}", "Catalog Exported", MessageBoxButton.OK, MessageBoxImage.Information);
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true }); } catch { }
            }
        }

        private void BtnNewTest_Click(object sender, RoutedEventArgs e)
        {
            bool hasUnsavedData = _currentTemplate == null &&
                (!string.IsNullOrWhiteSpace(TxtTestCode.Text) ||
                 !string.IsNullOrWhiteSpace(TxtTestName.Text) ||
                 CurrentParameters.Count > 0);

            if (hasUnsavedData)
            {
                var res = MessageBox.Show(
                    "You have entered details for a new test that have not been saved yet.\n\nDo you want to discard them and clear the form?",
                    "Discard Unsaved Test?",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (res != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            ResetEditor();
        }

        private void ResetEditor()
        {
            _currentTemplate = null;
            if (GridTemplates != null)
            {
                GridTemplates.SelectedItem = null;
            }

            if (TxtEditorTitle != null)
                TxtEditorTitle.Text = "➕ Create New Test";

            if (BtnSaveTest != null)
                BtnSaveTest.Content = "💾 Save New Test & Parameters";

            if (BtnDeleteTest != null)
                BtnDeleteTest.Visibility = Visibility.Collapsed;

            // Suggest next available number
            int maxNum = 0;
            foreach (var t in _allTemplates)
            {
                if (int.TryParse(t.TestCode, out int n) && n > maxNum) maxNum = n;
            }

            if (TxtTestCode != null)
                TxtTestCode.Text = (maxNum + 1).ToString();

            if (TxtTestName != null)
                TxtTestName.Text = "";

            if (TxtPrice != null)
                TxtPrice.Text = "500";

            if (CmbDepartment != null)
            {
                if (CmbDepartment.Items.Count > 0)
                {
                    CmbDepartment.SelectedIndex = 0;
                }
                else
                {
                    CmbDepartment.Text = "Department of Chemical Pathology";
                }
            }

            CurrentParameters.Clear();
            CurrentParameters.Add(new TestParameter
            {
                ParamCode = $"P_{maxNum + 1}",
                ParamName = "",
                NormalRange = "",
                Unit = "",
                DefaultVal = "",
                Interpretation = "",
                ParamOrder = 1
            });
        }

        private void BtnAddParam_Click(object sender, RoutedEventArgs e)
        {
            string code = TxtTestCode?.Text?.Trim() ?? "PARAM";
            CurrentParameters.Add(new TestParameter
            {
                ParamCode = $"P_{code}_{CurrentParameters.Count + 1}",
                ParamName = "",
                NormalRange = "",
                MinVal = 0,
                MaxVal = 0,
                Unit = "",
                DefaultVal = "",
                Interpretation = "",
                ParamOrder = CurrentParameters.Count + 1
            });
        }

        private void BtnInterpretation_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TestParameter param)
            {
                string testName = TxtTestName?.Text?.Trim() ?? _currentTemplate?.TestName ?? "Test";
                string testCode = TxtTestCode?.Text?.Trim() ?? _currentTemplate?.TestCode ?? "";

                var dialog = new ClinicalInterpretationDialog(testCode, testName, param.ParamName, param.Interpretation)
                {
                    Owner = Window.GetWindow(this)
                };

                if (dialog.ShowDialog() == true)
                {
                    param.Interpretation = dialog.InterpretationText;
                }
            }
        }

        private void BtnRemoveParam_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TestParameter param)
            {
                CurrentParameters.Remove(param);
                UpdateParamOrderNumbers();
            }
        }

        private void NumericOnly_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, @"^[0-9]+$");
        }

        private void GridParameters_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Commit && e.Column.Header is TextBlock tb && tb.Text.Contains("Normal Reference"))
            {
                if (e.EditingElement is TextBox txt && e.Row.Item is TestParameter param)
                {
                    string input = txt.Text?.Trim() ?? "";
                    if (TryParseAndFormatRange(input, out string formatted, out double min, out double max))
                    {
                        txt.Text = formatted;
                        param.NormalRange = formatted;
                        param.MinVal = min;
                        param.MaxVal = max;
                    }
                }
            }
        }

        public static bool TryParseAndFormatRange(string? input, out string formattedRange, out double minVal, out double maxVal)
        {
            formattedRange = (input ?? "").Trim();
            minVal = 0;
            maxVal = 0;
            if (string.IsNullOrWhiteSpace(input)) return false;

            // Matches patterns like "70-110", "70 - 110", "(70-110)", "4,000 - 11,000", "(4,000-11,000)", "(F) 11.5-16.5", "4,000,000 - 6,000,000"
            var match = Regex.Match(input.Trim(), @"^(?:\(([A-Za-z]+)\)\s*)?\(?\s*([0-9,]+(?:\.[0-9]+)?)\s*(?:-|–|—|\bto\b)\s*([0-9,]+(?:\.[0-9]+)?)\s*\)?$");
            if (match.Success)
            {
                string prefix = match.Groups[1].Success ? $"({match.Groups[1].Value}) " : "";
                string lowStr = match.Groups[2].Value.Trim();
                string highStr = match.Groups[3].Value.Trim();

                if (double.TryParse(lowStr.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double min) &&
                    double.TryParse(highStr.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out double max))
                {
                    minVal = min;
                    maxVal = max;
                    formattedRange = $"{prefix}({lowStr}-{highStr})";
                    return true;
                }
            }
            return false;
        }

        private void BtnSaveTest_Click(object sender, RoutedEventArgs e)
        {
            if (!AuthService.IsAdmin)
            {
                MessageBox.Show("Only Administrator can edit or create test templates.", "Permission Denied", MessageBoxButton.OK, MessageBoxImage.Stop);
                return;
            }

            string code = TxtTestCode.Text.Trim();
            string name = TxtTestName.Text.Trim();
            string dept = CmbDepartment?.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(dept))
            {
                dept = _currentTemplate?.Department ?? "Department of Chemical Pathology";
            }

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Test Number / Code and Test Name are required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(code, @"^[0-9]+$"))
            {
                MessageBox.Show("Test # must contain digits only.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!double.TryParse(TxtPrice.Text.Trim(), out double price) || price <= 0)
            {
                MessageBox.Show("Price must be a valid positive number in PKR.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (name.Length > 40)
            {
                name = name.Substring(0, 40);
            }

            // Ensure test name starts with the test number as required ("Keep the Numbering and test Name in same column")
            if (!name.StartsWith(code + " ") && !name.Equals(code, StringComparison.OrdinalIgnoreCase))
            {
                // Check if user already typed a different leading number
                var match = System.Text.RegularExpressions.Regex.Match(name, @"^\d+\s*");
                if (!match.Success)
                {
                    name = $"{code} {name}";
                    if (name.Length > 40)
                    {
                        name = name.Substring(0, 40);
                    }
                }
            }

            GridParameters.CommitEdit(DataGridEditingUnit.Cell, true);
            GridParameters.CommitEdit(DataGridEditingUnit.Row, true);
            UpdateParamOrderNumbers();

            if (CurrentParameters.Count == 0)
            {
                // Add a default parameter matching the test name
                CurrentParameters.Add(new TestParameter
                {
                    ParamCode = $"P_{code}",
                    ParamName = name,
                    NormalRange = "-",
                    Unit = "mg/dl"
                });
            }

            int pIndex = 1;
            foreach (var p in CurrentParameters)
            {
                if (string.IsNullOrWhiteSpace(p.ParamCode))
                    p.ParamCode = $"P_{code}_{pIndex}";
                if (string.IsNullOrWhiteSpace(p.ParamName) || p.ParamName == "Result" || p.ParamName == "Parameter")
                    p.ParamName = name;

                if (!string.IsNullOrWhiteSpace(p.NormalRange) && TryParseAndFormatRange(p.NormalRange, out string formattedRange, out double minV, out double maxV))
                {
                    p.NormalRange = formattedRange;
                    p.MinVal = minV;
                    p.MaxVal = maxV;
                }

                RememberFieldValue(ParameterNameMemory, TestService.MemoryKeyParameterName, p.ParamName);
                RememberFieldValue(NormalRangeMemory, TestService.MemoryKeyNormalRange, p.NormalRange);
                RememberFieldValue(UnitMemory, TestService.MemoryKeyUnit, p.Unit);

                pIndex++;
            }

            var t = new TestTemplate
            {
                Id = _currentTemplate?.Id ?? 0,
                TestCode = code,
                TestName = name,
                Department = dept,
                Price = price > 0 ? price : 500,
                Comments = "Screening test. Please correlate clinically.",
                Disclaimer = "This report is digitally generated and doesn't need signature."
            };

            var (success, message) = _testService.SaveTemplate(t, CurrentParameters.ToList());
            if (success)
            {
                MessageBox.Show(message, "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadTemplates();
                TemplatesChanged?.Invoke();
                var saved = _allTemplates.FirstOrDefault(x => x.TestCode.Equals(code, StringComparison.OrdinalIgnoreCase));
                if (saved != null)
                {
                    GridTemplates.SelectedItem = saved;
                    LoadTemplateIntoEditor(saved.Id);
                }
            }
            else
            {
                MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDeleteTest_Click(object sender, RoutedEventArgs e)
        {
            if (!AuthService.IsAdmin)
            {
                MessageBox.Show("Only Administrator can delete test templates.", "Permission Denied", MessageBoxButton.OK, MessageBoxImage.Stop);
                return;
            }

            if (_currentTemplate == null)
            {
                MessageBox.Show("Please select a test from the Test Catalog first to delete it.", "No Test Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var res = MessageBox.Show($"Are you sure you want to delete test '{_currentTemplate.TestName}' and all its parameters?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                var (success, message) = _testService.DeleteTemplate(_currentTemplate.Id);
                if (success)
                {
                    MessageBox.Show(message, "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    ResetEditor();
                    LoadTemplates();
                    TemplatesChanged?.Invoke();
                }
                else
                {
                    MessageBox.Show(message, "Delete Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        #region Parameter Reordering & Drag-Drop

        private void DragHandle_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement elem && elem.DataContext is TestParameter param)
            {
                _draggedParam = param;
                _dragStartPoint = e.GetPosition(GridParameters);
            }
        }

        private void ParamRow_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            // Don't initiate row drag if clicking on buttons, textboxes, or dropdowns
            if (FindVisualParent<TextBox>(source) != null ||
                FindVisualParent<Button>(source) != null ||
                FindVisualParent<ComboBox>(source) != null)
            {
                _draggedParam = null;
                return;
            }

            if (sender is DataGridRow row && row.DataContext is TestParameter param)
            {
                _draggedParam = param;
                _dragStartPoint = e.GetPosition(GridParameters);
            }
        }

        private void ParamRow_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && _draggedParam != null)
            {
                Point currentPos = e.GetPosition(GridParameters);
                Vector diff = _dragStartPoint - currentPos;
                if (Math.Abs(diff.X) > SystemParameters.MinimumHorizontalDragDistance ||
                    Math.Abs(diff.Y) > SystemParameters.MinimumVerticalDragDistance)
                {
                    try
                    {
                        DragDrop.DoDragDrop(GridParameters, _draggedParam, DragDropEffects.Move);
                    }
                    finally
                    {
                        _draggedParam = null;
                    }
                }
            }
        }

        private void ParamRow_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(TestParameter)))
            {
                var droppedParam = e.Data.GetData(typeof(TestParameter)) as TestParameter;
                var targetRow = FindVisualParent<DataGridRow>(e.OriginalSource as DependencyObject);
                var targetParam = targetRow?.DataContext as TestParameter;

                if (droppedParam != null && targetParam != null && droppedParam != targetParam)
                {
                    int oldIndex = CurrentParameters.IndexOf(droppedParam);
                    int newIndex = CurrentParameters.IndexOf(targetParam);

                    if (oldIndex >= 0 && newIndex >= 0)
                    {
                        CurrentParameters.Move(oldIndex, newIndex);
                        UpdateParamOrderNumbers();
                    }
                }
            }
        }

        private void BtnMoveParamUp_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TestParameter param)
            {
                int idx = CurrentParameters.IndexOf(param);
                if (idx > 0)
                {
                    CurrentParameters.Move(idx, idx - 1);
                    UpdateParamOrderNumbers();
                }
            }
        }

        private void BtnMoveParamDown_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is TestParameter param)
            {
                int idx = CurrentParameters.IndexOf(param);
                if (idx >= 0 && idx < CurrentParameters.Count - 1)
                {
                    CurrentParameters.Move(idx, idx + 1);
                    UpdateParamOrderNumbers();
                }
            }
        }

        private void UpdateParamOrderNumbers()
        {
            for (int i = 0; i < CurrentParameters.Count; i++)
            {
                CurrentParameters[i].ParamOrder = i + 1;
            }
        }

        private static T? FindVisualParent<T>(DependencyObject? child) where T : DependencyObject
        {
            while (child != null)
            {
                if (child is T parent) return parent;
                child = VisualTreeHelper.GetParent(child);
            }
            return null;
        }

        #endregion
    }
}
