using System.Drawing;
using System.Windows.Forms;
using Sports_Equipment.Reports.Services;

namespace Sports_Equipment.Forms
{
    /// <summary>
    /// Форма выбора справочников для выгрузки в Word.
    /// </summary>
    public sealed class DictionaryWordReportForm : Form
    {
        private readonly DictionaryWordReport _report;
        private readonly CheckBox _clientsCheckBox;
        private readonly CheckBox _tariffsCheckBox;
        private readonly CheckBox _inventoryCheckBox;

        public DictionaryWordReportForm(DictionaryWordReport report)
        {
            _report = report ?? throw new ArgumentNullException(nameof(report));

            Text = "Выгрузка справочников в Word";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(440, 270);
            Font = new Font("Segoe UI", 9F);

            var titleLabel = new Label
            {
                Text = "Выберите справочники для включения в документ:",
                AutoSize = true,
                Location = new Point(20, 20)
            };

            _clientsCheckBox = new CheckBox
            {
                Text = "Клиенты",
                Checked = true,
                AutoSize = true,
                Location = new Point(25, 65)
            };
            _tariffsCheckBox = new CheckBox
            {
                Text = "Тарифы",
                Checked = true,
                AutoSize = true,
                Location = new Point(25, 100)
            };
            _inventoryCheckBox = new CheckBox
            {
                Text = "Инвентарь",
                Checked = true,
                AutoSize = true,
                Location = new Point(25, 135)
            };

            var generateButton = new Button
            {
                Text = "Сформировать",
                Size = new Size(135, 36),
                Location = new Point(25, 205)
            };
            generateButton.Click += GenerateButton_Click;

            var cancelButton = new Button
            {
                Text = "Отмена",
                Size = new Size(110, 36),
                Location = new Point(175, 205),
                DialogResult = DialogResult.Cancel
            };

            Controls.AddRange(new Control[]
            {
                titleLabel, _clientsCheckBox, _tariffsCheckBox, _inventoryCheckBox,
                generateButton, cancelButton
            });

            AcceptButton = generateButton;
            CancelButton = cancelButton;
        }

        private void GenerateButton_Click(object? sender, EventArgs e)
        {
            if (!_clientsCheckBox.Checked && !_tariffsCheckBox.Checked && !_inventoryCheckBox.Checked)
            {
                MessageBox.Show(
                    "Выберите хотя бы один справочник.",
                    "Параметры отчета",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Title = "Сохранить отчет Word",
                Filter = "Документ Word (*.docx)|*.docx",
                DefaultExt = "docx",
                AddExtension = true,
                FileName = "Справочники_проката.docx",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                _report.Generate(
                    dialog.FileName,
                    _clientsCheckBox.Checked,
                    _tariffsCheckBox.Checked,
                    _inventoryCheckBox.Checked);

                MessageBox.Show(
                    $"Отчет успешно сформирован:\n{dialog.FileName}",
                    "Готово",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка формирования Word-отчета", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
