using System;
using System.Drawing;
using System.Windows.Forms;
namespace Sports_Equipment.Forms
{
    /// <summary>
    /// Диалог фиксации даты и времени возврата инвентаря.
    /// </summary>
    public sealed class RentalReturnForm : Form
    {
        private readonly DateTime _issueDate;
        private readonly DateTimePicker _dateTimePickerReturn;

        public DateTime ReturnDate => _dateTimePickerReturn.Value;

        public RentalReturnForm(DateTime issueDate, string tariffName)
        {
            _issueDate = issueDate;

            Text = "Оформление возврата";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(480, 230);

            var labelIssue = new Label
            {
                AutoSize = true,
                Location = new Point(20, 20),
                Text = $"Дата выдачи: {issueDate:dd.MM.yyyy HH:mm:ss}"
            };

            var labelTariff = new Label
            {
                AutoSize = true,
                Location = new Point(20, 55),
                Text = $"Тариф: {tariffName}"
            };

            var labelReturn = new Label
            {
                AutoSize = true,
                Location = new Point(20, 100),
                Text = "Дата и время возврата:"
            };

            _dateTimePickerReturn = new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy HH:mm:ss",
                ShowUpDown = true,
                Location = new Point(220, 95),
                Size = new Size(230, 27),
                MinDate = issueDate.Date,
                Value = DateTime.Now > issueDate ? DateTime.Now : issueDate.AddMinutes(1)
            };

            var buttonConfirm = new Button
            {
                Text = "Подтвердить возврат",
                Location = new Point(20, 165),
                Size = new Size(190, 38),
                DialogResult = DialogResult.None
            };
            buttonConfirm.Click += ButtonConfirm_Click;

            var buttonCancel = new Button
            {
                Text = "Отмена",
                Location = new Point(230, 165),
                Size = new Size(120, 38),
                DialogResult = DialogResult.Cancel
            };

            Controls.Add(labelIssue);
            Controls.Add(labelTariff);
            Controls.Add(labelReturn);
            Controls.Add(_dateTimePickerReturn);
            Controls.Add(buttonConfirm);
            Controls.Add(buttonCancel);

            AcceptButton = buttonConfirm;
            CancelButton = buttonCancel;
        }

        private void ButtonConfirm_Click(object? sender, EventArgs e)
        {
            if (_dateTimePickerReturn.Value <= _issueDate)
            {
                MessageBox.Show(
                    "Дата и время возврата должны быть позже даты и времени выдачи.",
                    "Проверка данных",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}