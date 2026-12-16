using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Sports_Equipment.Reports.Builders
{
    /// <summary>
    /// Строитель документа Word. Формирует заголовки, обычный текст и таблицы.
    /// </summary>
    public sealed class WordBuilder
    {
        private readonly Body _body;

        private WordBuilder(Body body)
        {
            _body = body;
        }

        public static void Build(string filePath, Action<WordBuilder> buildContent)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            ArgumentNullException.ThrowIfNull(buildContent);

            using var wordDocument = WordprocessingDocument.Create(
                filePath,
                WordprocessingDocumentType.Document);

            var mainPart = wordDocument.AddMainDocumentPart();
            mainPart.Document = new Document(new Body());

            var builder = new WordBuilder(mainPart.Document.Body!);
            buildContent(builder);

            mainPart.Document.Save();
        }

        public void AddTitle(string text)
        {
            _body.Append(CreateParagraph(text, bold: true, fontSizeHalfPoints: 32, JustificationValues.Center));
        }

        public void AddHeading(string text)
        {
            _body.Append(CreateParagraph(text, bold: true, fontSizeHalfPoints: 26, JustificationValues.Left));
        }

        public void AddText(string text)
        {
            _body.Append(CreateParagraph(text, bold: false, fontSizeHalfPoints: 22, JustificationValues.Left));
        }

        /// <summary>
        /// Добавляет таблицу. Первая строка становится заголовком, остальные — данными.
        /// LINQ First, Skip и Select используются при разделении и подготовке строк.
        /// </summary>
        public void AddTable(
            IEnumerable<string> headers,
            IEnumerable<IEnumerable<string>> rows,
            IReadOnlyList<int> columnWidthsDxa)
        {
            ArgumentNullException.ThrowIfNull(headers);
            ArgumentNullException.ThrowIfNull(rows);
            ArgumentNullException.ThrowIfNull(columnWidthsDxa);

            var normalizedRows = rows
                .Select(row => row.Select(value => value ?? string.Empty).ToList())
                .ToList();

            var allRows = new List<List<string>>
            {
                headers.Select(value => value ?? string.Empty).ToList()
            };
            allRows.AddRange(normalizedRows);

            var headerRow = allRows.First();
            var dataRows = allRows.Skip(1).Select(row => row.ToList()).ToList();

            if (headerRow.Count == 0)
            {
                throw new ArgumentException("В таблице должна быть хотя бы одна колонка.", nameof(headers));
            }

            if (columnWidthsDxa.Count != headerRow.Count)
            {
                throw new ArgumentException("Количество ширин должно совпадать с количеством колонок.", nameof(columnWidthsDxa));
            }

            if (columnWidthsDxa.Any(width => width <= 0))
            {
                throw new ArgumentException("Ширина каждой колонки должна быть положительной.", nameof(columnWidthsDxa));
            }

            if (dataRows.Any(row => row.Count != headerRow.Count))
            {
                throw new ArgumentException("Все строки таблицы должны содержать одинаковое количество колонок.", nameof(rows));
            }

            var table = new Table();
            var totalWidth = columnWidthsDxa.Sum();
            table.AppendChild(new TableProperties(
                new TableWidth
                {
                    Width = totalWidth.ToString(CultureInfo.InvariantCulture),
                    Type = TableWidthUnitValues.Dxa
                },
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 6U, Color = "7F7F7F" },
                    new LeftBorder { Val = BorderValues.Single, Size = 6U, Color = "7F7F7F" },
                    new BottomBorder { Val = BorderValues.Single, Size = 6U, Color = "7F7F7F" },
                    new RightBorder { Val = BorderValues.Single, Size = 6U, Color = "7F7F7F" },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4U, Color = "B7B7B7" },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4U, Color = "B7B7B7" })));

            var tableGrid = new TableGrid();
            foreach (var width in columnWidthsDxa)
            {
                tableGrid.Append(new GridColumn { Width = width.ToString(CultureInfo.InvariantCulture) });
            }
            table.AppendChild(tableGrid);

            table.Append(CreateTableRow(headerRow, columnWidthsDxa, isHeader: true));
            foreach (var row in dataRows)
            {
                table.Append(CreateTableRow(row, columnWidthsDxa, isHeader: false));
            }

            _body.Append(table);
            _body.Append(new Paragraph(new Run(new Break())));
        }

        private static TableRow CreateTableRow(
            IReadOnlyList<string> values,
            IReadOnlyList<int> widths,
            bool isHeader)
        {
            var row = new TableRow();

            for (var index = 0; index < values.Count; index++)
            {
                var runProperties = new RunProperties();
                runProperties.Append(new RunFonts { Ascii = "Arial", HighAnsi = "Arial", EastAsia = "Arial" });
                if (isHeader)
                {
                    runProperties.Append(new Bold());
                }
                runProperties.Append(new FontSize { Val = isHeader ? "20" : "18" });

                var paragraph = new Paragraph(
                    new ParagraphProperties(
                        new SpacingBetweenLines { After = "60" },
                        new Justification { Val = JustificationValues.Left }),
                    new Run(runProperties, new Text(values[index])
                    {
                        Space = SpaceProcessingModeValues.Preserve
                    }));

                var cellProperties = new TableCellProperties(
                    new TableCellWidth
                    {
                        Width = widths[index].ToString(CultureInfo.InvariantCulture),
                        Type = TableWidthUnitValues.Dxa
                    });

                if (isHeader)
                {
                    cellProperties.Append(new Shading
                    {
                        Val = ShadingPatternValues.Clear,
                        Fill = "D9EAF7"
                    });
                }
                cellProperties.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });

                row.Append(new TableCell(cellProperties, paragraph));
            }

            return row;
        }

        private static Paragraph CreateParagraph(
            string text,
            bool bold,
            int fontSizeHalfPoints,
            JustificationValues alignment)
        {
            var properties = new RunProperties();
            properties.Append(new RunFonts { Ascii = "Arial", HighAnsi = "Arial", EastAsia = "Arial" });
            if (bold)
            {
                properties.Append(new Bold());
            }
            properties.Append(new FontSize { Val = fontSizeHalfPoints.ToString(CultureInfo.InvariantCulture) });

            return new Paragraph(
                new ParagraphProperties(
                    new SpacingBetweenLines { After = "160" },
                    new Justification { Val = alignment }),
                new Run(properties, new Text(text ?? string.Empty)
                {
                    Space = SpaceProcessingModeValues.Preserve
                }));
        }
    }
}
