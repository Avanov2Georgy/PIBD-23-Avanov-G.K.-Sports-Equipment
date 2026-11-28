using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes.Charts;
using MigraDoc.Rendering;
using Sports_Equipment.Reports.Models;

namespace Sports_Equipment.Reports.Builders
{
    /// <summary>
    /// Строитель PDF-документа на основе MigraDoc.
    /// </summary>
    public sealed class PdfBuilder
    {
        private readonly Document _document;
        private readonly Section _section;

        public PdfBuilder()
        {
            _document = new Document();
            _document.Info.Title = "Отчет по прокату спортинвентаря";
            _document.Info.Subject = "Распределение выданного инвентаря по типам";

            var normalStyle = _document.Styles[StyleNames.Normal];
            normalStyle.Font.Name = "Arial";
            normalStyle.Font.Size = Unit.FromPoint(10);

            var headingStyle = _document.Styles[StyleNames.Heading1];
            headingStyle.Font.Name = "Arial";
            headingStyle.Font.Size = Unit.FromPoint(18);
            headingStyle.Font.Bold = true;

            _section = _document.AddSection();
            _section.PageSetup.TopMargin = Unit.FromCentimeter(2);
            _section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
            _section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
            _section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        }

        public void AddTitle(string title)
        {
            var paragraph = _section.AddParagraph(title);
            paragraph.Style = StyleNames.Heading1;
            paragraph.Format.Alignment = ParagraphAlignment.Center;
            paragraph.Format.SpaceAfter = Unit.FromPoint(16);
        }

        public void AddText(string text)
        {
            var paragraph = _section.AddParagraph(text);
            paragraph.Format.Font.Name = "Arial";
            paragraph.Format.Font.Size = Unit.FromPoint(11);
            paragraph.Format.SpaceAfter = Unit.FromPoint(8);
        }

        public void AddPieChart(IReadOnlyList<PieChartItem> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            if (items.Count == 0 || items.Any(item => item.Value <= 0))
            {
                throw new ArgumentException("Для круговой диаграммы нужны положительные значения.", nameof(items));
            }

            var chart = _section.AddChart(ChartType.Pie2D);
            chart.Width = Unit.FromCentimeter(16);
            chart.Height = Unit.FromCentimeter(11);
            chart.LineFormat.Color = Colors.DarkGray;
            chart.LineFormat.Width = Unit.FromPoint(0.8);

            var series = chart.SeriesCollection.AddSeries();
            series.HasDataLabel = true;
            series.DataLabel.Position = DataLabelPosition.Center;
            series.DataLabel.Font.Name = "Arial";
            series.DataLabel.Font.Size = Unit.FromPoint(11);
            series.DataLabel.Font.Bold = true;

            foreach (var item in items)
            {
                series.Add(item.Value);
            }

            var labels = chart.XValues.AddXSeries();
            labels.Add(items.Select(item => item.Label).ToArray());
            chart.RightArea.AddLegend();
        }

        public void Save(string filePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
            var renderer = new PdfDocumentRenderer
            {
                Document = _document
            };
            renderer.RenderDocument();
            renderer.PdfDocument.Save(filePath);
        }
    }
}
