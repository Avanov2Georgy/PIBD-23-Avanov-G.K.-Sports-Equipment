using System;
using System.Windows.Forms;
using Sports_Equipment.Entities;
using Sports_Equipment.Forms;
using Sports_Equipment.Repositories;
using Unity;

namespace Sports_Equipment
{
    public partial class RentalListForm : Form
    {
        private readonly IUnityContainer _container;
        private readonly IRentalRepository _rentalRepository;

        public RentalListForm(IUnityContainer container, IRentalRepository rentalRepository)
        {
            InitializeComponent();
            _container = container ?? throw new ArgumentNullException(nameof(container));
            _rentalRepository = rentalRepository ?? throw new ArgumentNullException(nameof(rentalRepository));

            DataGridViewRentals.CellFormatting += DataGridViewRentals_CellFormatting;
            Load += RentalListForm_Load;
        }

        private void RentalListForm_Load(object? sender, EventArgs e)
        {
            LoadList();
        }

        private void LoadList()
        {
            DataGridViewRentals.DataSource = _rentalRepository.ReadRentals();

            if (DataGridViewRentals.Columns[nameof(Rental.Id)] is not null)
                DataGridViewRentals.Columns[nameof(Rental.Id)].Visible = false;
            if (DataGridViewRentals.Columns[nameof(Rental.ClientId)] is not null)
                DataGridViewRentals.Columns[nameof(Rental.ClientId)].Visible = false;
            if (DataGridViewRentals.Columns[nameof(Rental.TariffId)] is not null)
                DataGridViewRentals.Columns[nameof(Rental.TariffId)].Visible = false;
            if (DataGridViewRentals.Columns[nameof(Rental.RentalItems)] is not null)
                DataGridViewRentals.Columns[nameof(Rental.RentalItems)].Visible = false;
        }

        // Пока инвентарь находится у клиента, итоговая стоимость ещё не зафиксирована.
        // После оформления возврата показывается рассчитанная сумма.
        private static void DataGridViewRentals_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (sender is not DataGridView grid || e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            var columnName = grid.Columns[e.ColumnIndex].DataPropertyName;
            if (string.IsNullOrEmpty(columnName))
                columnName = grid.Columns[e.ColumnIndex].Name;

            if (columnName == nameof(Rental.TotalCost)
                && grid.Rows[e.RowIndex].DataBoundItem is Rental rental)
            {
                e.Value = rental.ReturnDate.HasValue ? $"{rental.TotalCost:N2} ₽" : "—";
                e.FormattingApplied = true;
            }
        }

        private void ButtonAdd_Click(object? sender, EventArgs e)
        {
            using var form = _container.Resolve<RentalAddForm>();
            form.ShowDialog(this);
            LoadList();
        }

        private void ButtonReturn_Click(object? sender, EventArgs e)
        {
            var selectedRow = DataGridViewRentals.SelectedRows.Count > 0
                ? DataGridViewRentals.SelectedRows[0]
                : DataGridViewRentals.CurrentRow;

            if (selectedRow?.DataBoundItem is not Rental selectedRental)
            {
                MessageBox.Show(
                    "Пожалуйста, выберите выдачу для оформления возврата.",
                    "Возврат инвентаря",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (selectedRental.ReturnDate.HasValue)
            {
                MessageBox.Show(
                    "Возврат по выбранной выдаче уже оформлен.",
                    "Возврат инвентаря",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            using var returnForm = new RentalReturnForm(selectedRental.IssueDate, selectedRental.TariffName);
            if (returnForm.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                var totalCost = _rentalRepository.ReturnRental(selectedRental.Id, returnForm.ReturnDate);
                MessageBox.Show(
                    $"Возврат успешно оформлен.\nИтоговая стоимость проката: {totalCost:N2} руб.",
                    "Возврат оформлен",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                LoadList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка при оформлении возврата", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ButtonDelete_Click(object? sender, EventArgs e)
        {
            var selectedRow = DataGridViewRentals.SelectedRows.Count > 0
                ? DataGridViewRentals.SelectedRows[0]
                : DataGridViewRentals.CurrentRow;

            if (selectedRow?.DataBoundItem is not Rental selectedRental)
            {
                MessageBox.Show("Пожалуйста, выберите выдачу для удаления.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Вы уверены, что хотите удалить эту выдачу?", "Удаление", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    _rentalRepository.DeleteRental(selectedRental.Id);
                    LoadList();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка при удалении", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
