using System;
using System.Windows.Forms;
using Sports_Equipment.Entities;
using Sports_Equipment.Entities.Enums;
using Sports_Equipment.Repositories;

namespace Sports_Equipment.Forms
{
    public partial class InventoryItemEditForm : Form
    {
        private static readonly InventoryType[] InventoryTypeValues =
        {
            InventoryType.None,
            InventoryType.Skis,
            InventoryType.Snowboard,
            InventoryType.Bicycle
        };

        private static readonly InventoryCondition[] InventoryConditionValues =
        {
            InventoryCondition.Good,
            InventoryCondition.NeedsRepair,
            InventoryCondition.Broken
        };

        private readonly IInventoryItemRepository _inventoryRepository;
        private int? _itemId;

        public InventoryItemEditForm(IInventoryItemRepository inventoryRepository)
        {
            InitializeComponent();
            _inventoryRepository = inventoryRepository ?? throw new ArgumentNullException(nameof(inventoryRepository));

            // В интерфейсе показываем русские названия, а для сохранения
            // используем соответствующие значения перечислений.
            ComboBoxType.Items.AddRange(new object[]
            {
                "Нет",
                "Лыжи",
                "Сноуборд",
                "Велосипед"
            });
            ComboBoxType.SelectedIndex = 0;

            CheckedListBoxCondition.Items.AddRange(new object[]
            {
                "Хорошее",
                "Требует ремонта",
                "Сломано"
            });
        }

        public int InventoryItemId
        {
            set
            {
                _itemId = value;
                LoadItemData(value);
            }
        }

        private void LoadItemData(int id)
        {
            var item = _inventoryRepository.ReadInventoryItemById(id);
            if (item is null)
            {
                return;
            }

            TextBoxName.Text = item.Name;
            TextBoxSize.Text = item.Size;

            // SelectedIndex сопоставлен с массивом InventoryTypeValues.
            // Не присваиваем enum в ComboBox, содержащий текстовые элементы.
            ComboBoxType.SelectedIndex = Array.IndexOf(InventoryTypeValues, item.Type);
            if (ComboBoxType.SelectedIndex < 0)
            {
                ComboBoxType.SelectedIndex = 0;
            }

            // Элементы CheckedListBox — русские строки, поэтому сопоставляем
            // их с флагами по индексу, а не приводим строку к enum.
            for (var i = 0; i < InventoryConditionValues.Length; i++)
            {
                var flag = InventoryConditionValues[i];
                var isChecked = (item.Condition & flag) == flag;
                CheckedListBoxCondition.SetItemChecked(i, isChecked);
            }
        }

        private void ButtonSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TextBoxName.Text) || string.IsNullOrWhiteSpace(TextBoxSize.Text))
                {
                    throw new InvalidOperationException("Заполните текстовые поля (Название и Размер)!");
                }

                if (ComboBoxType.SelectedIndex < 0 || ComboBoxType.SelectedIndex >= InventoryTypeValues.Length)
                {
                    throw new InvalidOperationException("Выберите тип инвентаря!");
                }

                var condition = InventoryCondition.None;
                for (var i = 0; i < InventoryConditionValues.Length; i++)
                {
                    if (CheckedListBoxCondition.GetItemChecked(i))
                    {
                        condition |= InventoryConditionValues[i];
                    }
                }

                if (condition == InventoryCondition.None)
                {
                    throw new InvalidOperationException("Выберите хотя бы одно состояние инвентаря!");
                }

                var currentId = _itemId ?? 0;
                var type = InventoryTypeValues[ComboBoxType.SelectedIndex];
                var item = InventoryItem.CreateEntity(
                    currentId,
                    TextBoxName.Text.Trim(),
                    type,
                    TextBoxSize.Text.Trim(),
                    condition);

                if (_itemId.HasValue)
                {
                    _inventoryRepository.UpdateInventoryItem(item);
                }
                else
                {
                    _inventoryRepository.CreateInventoryItem(item);
                }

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
