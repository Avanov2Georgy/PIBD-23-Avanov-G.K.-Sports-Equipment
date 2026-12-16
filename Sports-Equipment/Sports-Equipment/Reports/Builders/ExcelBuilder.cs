using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using OpenXmlColor = DocumentFormat.OpenXml.Spreadsheet.Color;
using OpenXmlFont = DocumentFormat.OpenXml.Spreadsheet.Font;

namespace Sports_Equipment.Reports.Builders
{
    /// <summary>
    /// Строитель книги Excel с заголовком, текстом, форматированной таблицей и строкой итогов.
    /// Поддерживает настраиваемую ширину колонок, перенос текста и объединение строк заголовка.
    /// </summary>
    public sealed class ExcelBuilder : IDisposable
    {
        private SpreadsheetDocument? _document;
        private WorksheetPart? _worksheetPart;
        private SheetData? _sheetData;
        private uint _currentRow = 1;
        private int _maxColumnCount = 1;
        private double[] _columnWidths = Array.Empty<double>();
        private readonly List<uint> _rowsToMerge = new();

        public void Create(string filePath, string sheetName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            ArgumentException.ThrowIfNullOrWhiteSpace(sheetName);

            Dispose();
            _document = SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook);

            var workbookPart = _document.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();

            var worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
            _sheetData = new SheetData();
            worksheetPart.Worksheet = new Worksheet(_sheetData);
            _worksheetPart = worksheetPart;

            var stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = CreateStylesheet();
            stylesPart.Stylesheet.Save();

            var sheets = workbookPart.Workbook.AppendChild(new Sheets());
            sheets.Append(new Sheet
            {
                Id = workbookPart.GetIdOfPart(worksheetPart),
                SheetId = 1U,
                Name = NormalizeSheetName(sheetName)
            });

            workbookPart.Workbook.Save();
            SetColumnWidths(Enumerable.Repeat(18D, 20).ToArray());
        }

        /// <summary>
        /// Задаёт ширину каждой колонки листа в порядке A, B, C и т.д.
        /// </summary>
        public void SetColumnWidths(IReadOnlyList<double> widths)
        {
            EnsureCreated();
            ArgumentNullException.ThrowIfNull(widths);
            if (widths.Count == 0 || widths.Any(width => width <= 0 || double.IsNaN(width) || double.IsInfinity(width)))
            {
                throw new ArgumentException("Ширина каждой колонки должна быть положительным числом.", nameof(widths));
            }

            _columnWidths = widths.ToArray();
            var columns = new Columns();
            for (var index = 0; index < _columnWidths.Length; index++)
            {
                columns.Append(new Column
                {
                    Min = (uint)(index + 1),
                    Max = (uint)(index + 1),
                    Width = _columnWidths[index],
                    CustomWidth = true
                });
            }

            var existingColumns = _worksheetPart!.Worksheet.GetFirstChild<Columns>();
            existingColumns?.Remove();
            _worksheetPart.Worksheet.InsertBefore(columns, _sheetData);
        }

        public void AddTitle(string title)
        {
            EnsureCreated();
            AppendRow(new[] { CreateCell(title, 1U) }, height: 34D);
            _rowsToMerge.Add(_currentRow - 1);
        }

        public void AddText(string text)
        {
            EnsureCreated();
            AppendRow(new[] { CreateCell(text, 7U) }, height: 28D);
            _rowsToMerge.Add(_currentRow - 1);
        }

        /// <summary>
        /// Добавляет подзаголовок раздела отчёта.
        /// </summary>
        public void AddSectionHeading(string text)
        {
            EnsureCreated();
            AppendRow(new[] { CreateCell(text, 8U) }, height: 26D);
            _rowsToMerge.Add(_currentRow - 1);
        }

        /// <summary>
        /// Добавляет таблицу с проверкой количества колонок в каждой строке.
        /// Если передана строка итогов, она форматируется жирным шрифтом.
        /// Высота строк рассчитывается с учётом ширины колонок и переноса текста.
        /// </summary>
        public void AddTable(
            IReadOnlyList<string> headers,
            IEnumerable<IReadOnlyList<object?>> rows,
            IReadOnlyList<object?>? totalRow = null)
        {
            EnsureCreated();
            ArgumentNullException.ThrowIfNull(headers);
            ArgumentNullException.ThrowIfNull(rows);

            if (headers.Count == 0)
            {
                throw new ArgumentException("В таблице должна быть хотя бы одна колонка.", nameof(headers));
            }

            var materializedRows = rows.Select(row => row.ToList()).ToList();
            if (materializedRows.Any(row => row.Count != headers.Count))
            {
                throw new ArgumentException("Количество значений в строке не совпадает с количеством заголовков.", nameof(rows));
            }

            if (totalRow is not null && totalRow.Count != headers.Count)
            {
                throw new ArgumentException("Количество значений в строке «Итого» не совпадает с количеством заголовков.", nameof(totalRow));
            }

            _maxColumnCount = Math.Max(_maxColumnCount, headers.Count);
            AppendRow(headers.Select(value => CreateCell(value, 2U)), height: EstimateRowHeight(headers.Cast<object?>().ToList(), 42D));

            foreach (var row in materializedRows)
            {
                AppendRow(row.Select(value => CreateCell(value, 3U)), height: EstimateRowHeight(row, 30D));
            }

            if (totalRow is not null)
            {
                var totalValues = totalRow.ToList();
                AppendRow(totalValues.Select(value => CreateCell(value, 4U)), height: EstimateRowHeight(totalValues, 32D));
            }

            AppendRow(new[] { CreateCell(string.Empty, 0U) }, height: 10D);
        }

        public void Save()
        {
            EnsureCreated();
            AddMergedHeaderRows();
            _worksheetPart!.Worksheet.Save();
            _document!.WorkbookPart!.Workbook.Save();
            _document.Dispose();
            _document = null;
            _worksheetPart = null;
            _sheetData = null;
            _currentRow = 1;
            _maxColumnCount = 1;
            _columnWidths = Array.Empty<double>();
            _rowsToMerge.Clear();
        }

        public void Dispose()
        {
            _document?.Dispose();
            _document = null;
            _worksheetPart = null;
            _sheetData = null;
            _currentRow = 1;
            _maxColumnCount = 1;
            _columnWidths = Array.Empty<double>();
            _rowsToMerge.Clear();
        }

        private void AppendRow(IEnumerable<Cell> cells, double? height = null)
        {
            var row = new Row { RowIndex = _currentRow++ };
            if (height.HasValue)
            {
                row.Height = height.Value;
                row.CustomHeight = true;
            }

            var columnIndex = 1;
            foreach (var cell in cells)
            {
                cell.CellReference = GetColumnName(columnIndex) + row.RowIndex;
                row.Append(cell);
                columnIndex++;
            }
            _sheetData!.Append(row);
        }

        private double EstimateRowHeight(IReadOnlyList<object?> values, double minimumHeight)
        {
            var maxLines = 1;
            for (var index = 0; index < values.Count; index++)
            {
                var text = Convert.ToString(values[index], CultureInfo.CurrentCulture) ?? string.Empty;
                if (string.IsNullOrEmpty(text) || IsNumeric(values[index]))
                {
                    continue;
                }

                var width = index < _columnWidths.Length ? _columnWidths[index] : 18D;
                var charactersPerLine = Math.Max(6D, width * 0.9D);
                var lineCount = text
                    .Split('\n')
                    .Select(line => Math.Max(1, (int)Math.Ceiling(line.Length / charactersPerLine)))
                    .Sum();
                maxLines = Math.Max(maxLines, lineCount);
            }

            return Math.Clamp(Math.Max(minimumHeight, 8D + maxLines * 16D), minimumHeight, 100D);
        }

        private void AddMergedHeaderRows()
        {
            if (_rowsToMerge.Count == 0 || _maxColumnCount <= 1)
            {
                return;
            }

            var mergeCells = new MergeCells();
            foreach (var rowIndex in _rowsToMerge)
            {
                mergeCells.Append(new MergeCell
                {
                    Reference = $"A{rowIndex}:{GetColumnName(_maxColumnCount)}{rowIndex}"
                });
            }

            _worksheetPart!.Worksheet.InsertAfter(mergeCells, _sheetData);
        }

        private static Cell CreateCell(object? value, uint styleIndex)
        {
            var cell = new Cell { StyleIndex = styleIndex };

            if (value is null)
            {
                cell.DataType = CellValues.InlineString;
                cell.InlineString = new InlineString(new Text(string.Empty));
                return cell;
            }

            if (IsNumeric(value))
            {
                if (value is decimal)
                {
                    cell.StyleIndex = styleIndex == 4U ? 6U : 5U;
                }

                cell.DataType = CellValues.Number;
                cell.CellValue = new CellValue(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "0");
                return cell;
            }

            cell.DataType = CellValues.InlineString;
            cell.InlineString = new InlineString(new Text(Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty)
            {
                Space = SpaceProcessingModeValues.Preserve
            });
            return cell;
        }

        private static bool IsNumeric(object? value)
        {
            return value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
        }

        private static Stylesheet CreateStylesheet()
        {
            var numberFormats = new NumberingFormats(
                new NumberingFormat
                {
                    NumberFormatId = 164U,
                    FormatCode = "#,##0.00"
                })
            {
                Count = 1U
            };

            var fonts = new Fonts(
                new OpenXmlFont(),
                new OpenXmlFont(new Bold(), new FontSize { Val = 16D }),
                new OpenXmlFont(new Bold(), new FontSize { Val = 11D }))
            {
                Count = 3U
            };

            var fills = new Fills(
                new Fill(new PatternFill { PatternType = PatternValues.None }),
                new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
                new Fill(new PatternFill
                {
                    PatternType = PatternValues.Solid,
                    ForegroundColor = new ForegroundColor { Rgb = "FFD9EAF7" },
                    BackgroundColor = new BackgroundColor { Indexed = 64U }
                }),
                new Fill(new PatternFill
                {
                    PatternType = PatternValues.Solid,
                    ForegroundColor = new ForegroundColor { Rgb = "FFE2F0D9" },
                    BackgroundColor = new BackgroundColor { Indexed = 64U }
                }))
            {
                Count = 4U
            };

            var borders = new Borders(
                new Border(),
                new Border(
                    new LeftBorder { Style = BorderStyleValues.Thin, Color = new OpenXmlColor { Auto = true } },
                    new RightBorder { Style = BorderStyleValues.Thin, Color = new OpenXmlColor { Auto = true } },
                    new TopBorder { Style = BorderStyleValues.Thin, Color = new OpenXmlColor { Auto = true } },
                    new BottomBorder { Style = BorderStyleValues.Thin, Color = new OpenXmlColor { Auto = true } },
                    new DiagonalBorder()))
            {
                Count = 2U
            };

            var cellFormats = new CellFormats(
                new CellFormat { FontId = 0U, FillId = 0U, BorderId = 0U },
                new CellFormat
                {
                    FontId = 1U,
                    FillId = 0U,
                    BorderId = 0U,
                    FormatId = 0U,
                    ApplyFont = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment { Horizontal = HorizontalAlignmentValues.Left, Vertical = VerticalAlignmentValues.Center }
                },
                new CellFormat
                {
                    FontId = 2U,
                    FillId = 2U,
                    BorderId = 1U,
                    FormatId = 0U,
                    ApplyFont = true,
                    ApplyFill = true,
                    ApplyBorder = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment { Horizontal = HorizontalAlignmentValues.Center, Vertical = VerticalAlignmentValues.Center, WrapText = true }
                },
                new CellFormat
                {
                    FontId = 0U,
                    FillId = 0U,
                    BorderId = 1U,
                    FormatId = 0U,
                    ApplyBorder = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment { Vertical = VerticalAlignmentValues.Center, WrapText = true }
                },
                new CellFormat
                {
                    FontId = 2U,
                    FillId = 3U,
                    BorderId = 1U,
                    FormatId = 0U,
                    ApplyFont = true,
                    ApplyFill = true,
                    ApplyBorder = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment { Horizontal = HorizontalAlignmentValues.Center, Vertical = VerticalAlignmentValues.Center, WrapText = true }
                },
                new CellFormat
                {
                    NumberFormatId = 164U,
                    FontId = 0U,
                    FillId = 0U,
                    BorderId = 1U,
                    FormatId = 0U,
                    ApplyNumberFormat = true,
                    ApplyBorder = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment { Vertical = VerticalAlignmentValues.Center, Horizontal = HorizontalAlignmentValues.Right }
                },
                new CellFormat
                {
                    NumberFormatId = 164U,
                    FontId = 2U,
                    FillId = 3U,
                    BorderId = 1U,
                    FormatId = 0U,
                    ApplyNumberFormat = true,
                    ApplyFont = true,
                    ApplyFill = true,
                    ApplyBorder = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment { Horizontal = HorizontalAlignmentValues.Center, Vertical = VerticalAlignmentValues.Center }
                },
                // Обычный текст без рамок; строка объединяется на ширину отчёта.
                new CellFormat
                {
                    FontId = 0U,
                    FillId = 0U,
                    BorderId = 0U,
                    ApplyAlignment = true,
                    Alignment = new Alignment { Horizontal = HorizontalAlignmentValues.Left, Vertical = VerticalAlignmentValues.Center }
                },
                // Подзаголовок раздела.
                new CellFormat
                {
                    FontId = 2U,
                    FillId = 2U,
                    BorderId = 0U,
                    ApplyFont = true,
                    ApplyFill = true,
                    ApplyAlignment = true,
                    Alignment = new Alignment { Horizontal = HorizontalAlignmentValues.Left, Vertical = VerticalAlignmentValues.Center }
                })
            {
                Count = 9U
            };

            var cellStyleFormats = new CellStyleFormats(
                new CellFormat
                {
                    NumberFormatId = 0U,
                    FontId = 0U,
                    FillId = 0U,
                    BorderId = 0U
                })
            {
                Count = 1U
            };

            var cellStyles = new CellStyles(
                new CellStyle
                {
                    Name = "Normal",
                    FormatId = 0U,
                    BuiltinId = 0U
                })
            {
                Count = 1U
            };

            var stylesheet = new Stylesheet();
            stylesheet.Append(numberFormats);
            stylesheet.Append(fonts);
            stylesheet.Append(fills);
            stylesheet.Append(borders);
            stylesheet.Append(cellStyleFormats);
            stylesheet.Append(cellFormats);
            stylesheet.Append(cellStyles);
            return stylesheet;
        }

        private static string GetColumnName(int columnNumber)
        {
            var name = string.Empty;
            while (columnNumber > 0)
            {
                var remainder = (columnNumber - 1) % 26;
                name = (char)('A' + remainder) + name;
                columnNumber = (columnNumber - 1) / 26;
            }
            return name;
        }

        private static string NormalizeSheetName(string value)
        {
            var invalid = new[] { '\\', '/', '?', '*', '[', ']', ':' };
            var normalized = new string(value.Where(character => !invalid.Contains(character)).ToArray());
            normalized = string.IsNullOrWhiteSpace(normalized) ? "Отчет" : normalized;
            return normalized.Length > 31 ? normalized[..31] : normalized;
        }

        private void EnsureCreated()
        {
            if (_document is null || _worksheetPart is null || _sheetData is null)
            {
                throw new InvalidOperationException("Сначала необходимо вызвать Create().");
            }
        }
    }
}
