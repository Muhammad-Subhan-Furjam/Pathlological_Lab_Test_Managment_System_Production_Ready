using System;
using System.Windows;
using System.Windows.Controls;

namespace PathoLabProCSharp.Views
{
    public partial class AdviceNoteDialog : Window
    {
        public string AdviceNote { get; private set; } = string.Empty;

        public AdviceNoteDialog(string patientInfo, string currentNote)
        {
            InitializeComponent();
            TxtPatientInfo.Text = string.IsNullOrWhiteSpace(patientInfo) ? "Patient: General" : patientInfo;
            TxtAdviceNote.Text = currentNote ?? string.Empty;
            TxtAdviceNote.Focus();
            if (!string.IsNullOrEmpty(TxtAdviceNote.Text))
            {
                TxtAdviceNote.Select(TxtAdviceNote.Text.Length, 0);
            }
        }

        private void BtnPreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string preset)
            {
                if (string.IsNullOrWhiteSpace(TxtAdviceNote.Text))
                {
                    TxtAdviceNote.Text = preset;
                }
                else
                {
                    TxtAdviceNote.Text = TxtAdviceNote.Text.TrimEnd() + "\n" + preset;
                }
                TxtAdviceNote.Focus();
                TxtAdviceNote.Select(TxtAdviceNote.Text.Length, 0);
            }
        }

        private void BtnClearText_Click(object sender, RoutedEventArgs e)
        {
            TxtAdviceNote.Clear();
            TxtAdviceNote.Focus();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            AdviceNote = TxtAdviceNote.Text.Trim();
            DialogResult = true;
            Close();
        }
    }
}

