using System.Drawing;
using System.Windows.Forms;
using Sports_Equipment.Reports.Services;

namespace Sports_Equipment.Forms
{
    /// <summary>
    /// Форма выбора даты для PDF-отчета с круговой диаграммой.
    /// </summary>
    public sealed class DailyRentalPdfReportForm : Form
    {
        private readonly DailyRentalPdfReport _report;
        private readonly DateTimePicker _reportDatePicker;

        public DailyRentalPdfReportForm(DailyRentalPdfReport report)
        {
            _report = report ?? throw new ArgumentNullException(nameof(report));

            Text = "Диаграмма выдач в PDF";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(470, 205);
            Font = new Font("Segoe UI", 9F);

            var dateLabel = new Label
            {
                Text = "Дата выдачи:",
                AutoSize = true,
                Location = new Point(25, 35)
            };
            _reportDatePicker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(160, 30),
                Width = 160,
                Value = DateTime.Today
            };

            var descriptionLabel = new Label
            {
                Text = "PDF содержит круговую диаграмму распределения выданного инвентаря по типам.",
                Location = new Point(25, 75),
                Size = new Size(420, 42)
            };

            var generateButton = new Button
            {
                Text = "Сформировать",
                Size = new Size(135, 36),
                Location = new Point(25, 145)
            };
            generateButton.Click += GenerateButton_Click;

            var cancelButton = new Button
            {
                Text = "Отмена",
                Size = new Size(110, 36),
                Location = new Point(175, 145),
                DialogResult = DialogResult.Cancel
            };

            Controls.AddRange(new Control[] { dateLabel, _reportDatePicker, descriptionLabel, generateButton, cancelButton });
            AcceptButton = generateButton;
            CancelButton = cancelButton;
        }

        private void GenerateButton_Click(object? sender, EventArgs e)
        {
            using var dialog = new SaveFileDialog
            {
                Title = "Сохранить отчет PDF",
                Filter = "Документ PDF (*.pdf)|*.pdf",
                DefaultExt = "pdf",
                AddExtension = true,
                FileName = "Распределение_инвентаря.pdf",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                _report.Generate(dialog.FileName, _reportDatePicker.Value.Date);
                MessageBox.Show(
                    $"Отчет успешно сформирован:\n{dialog.FileName}",
                    "Готово",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка формирования PDF-отчета", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
