using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Sports_Equipment.Entities;
using Sports_Equipment.Entities.Enums;
using Sports_Equipment.Forms;
using Sports_Equipment.Repositories;
using Unity;

namespace Sports_Equipment
{
    public partial class InventoryItemListForm : Form
    {
        private readonly IUnityContainer _container;
        private readonly IInventoryItemRepository _inventoryRepository;

        public InventoryItemListForm(IUnityContainer container, IInventoryItemRepository inventoryRepository)
        {
            InitializeComponent();
            _container = container ?? throw new ArgumentNullException(nameof(container));
            _inventoryRepository = inventoryRepository ?? throw new ArgumentNullException(nameof(inventoryRepository));

            DataGridViewInventory.CellFormatting += DataGridViewInventory_CellFormatting;
            Load += InventoryItemListForm_Load;
        }

        private void InventoryItemListForm_Load(object? sender, EventArgs e)
        {
            LoadList();
        }

        private void LoadList()
        {
            DataGridViewInventory.DataSource = _inventoryRepository.ReadInventoryItems();

            if (DataGridViewInventory.Columns[nameof(InventoryItem.Id)] is not null)
            {
                DataGridViewInventory.Columns[nameof(InventoryItem.Id)].Visible = false;
            }
        }

        // Enum-значения в модели и БД остаются типизированными,
        // а пользователю в таблице показываются русские названия.
        private static void DataGridViewInventory_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (sender is not DataGridView grid || e.Value is null)
            {
                return;
            }

            var columnName = grid.Columns[e.ColumnIndex].DataPropertyName;
            if (string.IsNullOrEmpty(columnName))
            {
                columnName = grid.Columns[e.ColumnIndex].Name;
            }

            if (columnName == nameof(InventoryItem.Type) && e.Value is InventoryType type)
            {
                e.Value = GetInventoryTypeName(type);
                e.FormattingApplied = true;
            }
            else if (columnName == nameof(InventoryItem.Condition) && e.Value is InventoryCondition condition)
            {
                e.Value = GetInventoryConditionName(condition);
                e.FormattingApplied = true;
            }
        }

        private static string GetInventoryTypeName(InventoryType type)
        {
            return type switch
            {
                InventoryType.None => "Нет",
                InventoryType.Skis => "Лыжи",
                InventoryType.Snowboard => "Сноуборд",
                InventoryType.Bicycle => "Велосипед",
                _ => "Неизвестно"
            };
        }

        private static string GetInventoryConditionName(InventoryCondition condition)
        {
            var names = new List<string>();

            if ((condition & InventoryCondition.Good) == InventoryCondition.Good)
            {
                names.Add("Хорошее");
            }

            if ((condition & InventoryCondition.NeedsRepair) == InventoryCondition.NeedsRepair)
            {
                names.Add("Требует ремонта");
            }

            if ((condition & InventoryCondition.Broken) == InventoryCondition.Broken)
            {
                names.Add("Сломано");
            }

            return names.Count == 0 ? "Не указано" : string.Join(", ", names);
        }

        private void ButtonAdd_Click(object? sender, EventArgs e)
        {
            _container.Resolve<InventoryItemEditForm>().ShowDialog();
            LoadList();
        }

        private void ButtonEdit_Click(object? sender, EventArgs e)
        {
            if (DataGridViewInventory.SelectedRows.Count < 1)
            {
                MessageBox.Show("Пожалуйста, выберите инвентарь для редактирования.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var id = Convert.ToInt32(DataGridViewInventory.SelectedRows[0].Cells[nameof(InventoryItem.Id)].Value);
            var editForm = _container.Resolve<InventoryItemEditForm>();
            editForm.InventoryItemId = id;
            editForm.ShowDialog();

            LoadList();
        }

        private void ButtonDelete_Click(object? sender, EventArgs e)
        {
            if (DataGridViewInventory.SelectedRows.Count < 1)
            {
                MessageBox.Show("Пожалуйста, выберите инвентарь для удаления.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var id = Convert.ToInt32(DataGridViewInventory.SelectedRows[0].Cells[nameof(InventoryItem.Id)].Value);

            if (MessageBox.Show("Вы уверены, что хотите удалить этот инвентарь?", "Удаление", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _inventoryRepository.DeleteInventoryItem(id);
                LoadList();
            }
        }
    }
}
