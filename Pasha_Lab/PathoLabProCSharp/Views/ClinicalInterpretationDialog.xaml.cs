using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace PathoLabProCSharp.Views
{
    public partial class ClinicalInterpretationDialog : Window
    {
        public string InterpretationText { get; private set; } = string.Empty;

        public ClinicalInterpretationDialog(string testCode, string testName, string paramName, string? initialText, string? customTitle = null)
        {
            InitializeComponent();

            string displayCode = string.IsNullOrWhiteSpace(testCode) ? "--" : testCode;
            string displayName = string.IsNullOrWhiteSpace(testName) ? "Lab Test" : testName;
            string displayParam = string.IsNullOrWhiteSpace(paramName) ? "Default Parameter" : paramName;

            if (!string.IsNullOrWhiteSpace(customTitle))
            {
                Title = $"{customTitle} Editor";
                TxtHeaderTitle.Text = $"📝 {customTitle}: {displayName}";
                TxtTestDetails.Text = $"Test: #{displayCode} {displayName} | {displayParam}";
            }
            else
            {
                TxtHeaderTitle.Text = $"📝 Interpretation: {displayName}";
                TxtTestDetails.Text = $"Test Code: #{displayCode} | Parameter: {displayParam}";
            }

            TxtInterpretation.Text = initialText ?? string.Empty;
            UpdateCounts();

            Loaded += (s, e) =>
            {
                TxtInterpretation.Focus();
                TxtInterpretation.CaretIndex = TxtInterpretation.Text.Length;
            };
        }

        private void TxtInterpretation_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateCounts();
        }

        private void UpdateCounts()
        {
            if (TxtCharCount == null || TxtInterpretation == null) return;

            string text = TxtInterpretation.Text ?? "";
            int charCount = text.Length;

            int wordCount = 0;
            if (!string.IsNullOrWhiteSpace(text))
            {
                var matches = Regex.Matches(text.Trim(), @"\S+");
                wordCount = matches.Count;
            }

            TxtCharCount.Text = $"{wordCount} words | {charCount} characters";
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtInterpretation.Text)) return;

            var result = MessageBox.Show(
                "Are you sure you want to clear the entire interpretation text?",
                "Clear Interpretation",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                TxtInterpretation.Text = string.Empty;
                TxtInterpretation.Focus();
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            InterpretationText = TxtInterpretation.Text.Trim();
            DialogResult = true;
            Close();
        }
    }
}
