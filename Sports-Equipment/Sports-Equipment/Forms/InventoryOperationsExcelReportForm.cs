using System.Drawing;
using System.Windows.Forms;
using Sports_Equipment.Reports.Services;

namespace Sports_Equipment.Forms
{
    /// <summary>
    /// Форма настройки Excel-отчета по выдачам и возвратам инвентаря за период.
    /// </summary>
    public sealed class InventoryOperationsExcelReportForm : Form
    {
        private readonly InventoryOperationsExcelReport _report;
        private readonly ComboBox _directoryComboBox;
        private readonly DateTimePicker _dateFromPicker;
        private readonly DateTimePicker _dateToPicker;

        public InventoryOperationsExcelReportForm(InventoryOperationsExcelReport report)
        {
            _report = report ?? throw new ArgumentNullException(nameof(report));

            Text = "Выгрузка операций в Excel";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(540, 265);
            Font = new Font("Segoe UI", 9F);

            var directoryLabel = new Label
            {
                Text = "Справочник:",
                AutoSize = true,
                Location = new Point(25, 28)
            };
            _directoryComboBox = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(170, 23),
                Width = 320
            };
            _directoryComboBox.Items.Add("Инвентарь");
            _directoryComboBox.SelectedIndex = 0;

            var dateFromLabel = new Label
            {
                Text = "Дата начала:",
                AutoSize = true,
                Location = new Point(25, 78)
            };
            _dateFromPicker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(170, 73),
                Width = 150,
                Value = DateTime.Today.AddDays(-30)
            };

            var dateToLabel = new Label
            {
                Text = "Дата окончания:",
                AutoSize = true,
                Location = new Point(25, 123)
            };
            _dateToPicker = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Location = new Point(170, 118),
                Width = 150,
                Value = DateTime.Today
            };

            var hintLabel = new Label
            {
                Text = "Отчет объединяет события выдачи и возврата в одну таблицу.",
                AutoSize = false,
                Location = new Point(25, 160),
                Size = new Size(485, 30)
            };

            var generateButton = new Button
            {
                Text = "Сформировать",
                Size = new Size(135, 36),
                Location = new Point(25, 210)
            };
            generateButton.Click += GenerateButton_Click;

            var cancelButton = new Button
            {
                Text = "Отмена",
                Size = new Size(110, 36),
                Location = new Point(175, 210),
                DialogResult = DialogResult.Cancel
            };

            Controls.AddRange(new Control[]
            {
                directoryLabel, _directoryComboBox,
                dateFromLabel, _dateFromPicker,
                dateToLabel, _dateToPicker,
                hintLabel, generateButton, cancelButton
            });

            AcceptButton = generateButton;
            CancelButton = cancelButton;
        }

        private void GenerateButton_Click(object? sender, EventArgs e)
        {
            if (_directoryComboBox.SelectedItem is null)
            {
                MessageBox.Show("Выберите справочник.", "Параметры отчета", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_dateFromPicker.Value.Date > _dateToPicker.Value.Date)
            {
                MessageBox.Show(
                    "Дата начала периода не может быть позже даты окончания.",
                    "Проверка периода",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Title = "Сохранить отчет Excel",
                Filter = "Книга Excel (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                AddExtension = true,
                FileName = "Движение_инвентаря.xlsx",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                _report.Generate(
                    dialog.FileName,
                    _directoryComboBox.SelectedItem?.ToString() ?? string.Empty,
                    _dateFromPicker.Value.Date,
                    _dateToPicker.Value.Date);
                MessageBox.Show(
                    $"Отчет успешно сформирован:\n{dialog.FileName}",
                    "Готово",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка формирования Excel-отчета", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
