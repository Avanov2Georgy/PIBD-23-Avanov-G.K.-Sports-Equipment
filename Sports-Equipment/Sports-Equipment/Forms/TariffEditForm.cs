using System;
using System.Windows.Forms;
using Sports_Equipment.Entities;
using Sports_Equipment.Repositories;
using Sports_Equipment.Services;

namespace Sports_Equipment.Forms
{
    public partial class TariffEditForm : Form
    {
        private readonly ITariffRepository _tariffRepository;
        private int? _tariffId;

        public TariffEditForm(ITariffRepository tariffRepository)
        {
            InitializeComponent();
            _tariffRepository = tariffRepository ?? throw new ArgumentNullException(nameof(tariffRepository));

            ComboBoxBillingPeriod.Items.AddRange(new object[]
            {
                "Почасовой (цена за 1 час)",
                "Посуточный (цена за 1 сутки)"
            });
            ComboBoxBillingPeriod.SelectedIndex = -1;
        }

        public int TariffId
        {
            set
            {
                _tariffId = value;
                LoadTariffData(value);
            }
        }

        private void LoadTariffData(int id)
        {
            var tariff = _tariffRepository.ReadTariffById(id);
            if (tariff is null)
                return;

            NumericUpDownPrice.Value = Math.Min(NumericUpDownPrice.Maximum, Math.Max(NumericUpDownPrice.Minimum, tariff.Price));

            if (RentalCostCalculator.TryGetTariffDetails(tariff.Name, out var period, out var title))
            {
                ComboBoxBillingPeriod.SelectedIndex = period == TariffBillingPeriod.Hourly ? 0 : 1;
                TextBoxName.Text = title;
            }
            else
            {
                // Для старых тарифов без указания периода пользователь должен выбрать его вручную.
                TextBoxName.Text = tariff.Name;
                ComboBoxBillingPeriod.SelectedIndex = -1;
            }
        }

        private void ButtonSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TextBoxName.Text))
                    throw new InvalidOperationException("Название тарифа не может быть пустым!");

                if (ComboBoxBillingPeriod.SelectedIndex < 0)
                    throw new InvalidOperationException("Выберите период тарификации: почасовой или посуточный.");

                var period = ComboBoxBillingPeriod.SelectedIndex == 0
                    ? TariffBillingPeriod.Hourly
                    : TariffBillingPeriod.Daily;
                var storedName = RentalCostCalculator.FormatTariffName(TextBoxName.Text, period);
                var tariff = Tariff.CreateEntity(_tariffId ?? 0, storedName, NumericUpDownPrice.Value);

                if (_tariffId.HasValue)
                    _tariffRepository.UpdateTariff(tariff);
                else
                    _tariffRepository.CreateTariff(tariff);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка при сохранении", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ButtonCancel_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
