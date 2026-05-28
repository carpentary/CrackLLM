using System;
using System.Globalization;
using System.Windows.Data;
using Markdig;

namespace CrackManagementUI.Converters
{
    public class MarkdownToHtmlConverter : IValueConverter
    {
        private static readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .Build();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string markdown)
            {
                return Markdig.Markdown.ToHtml(markdown, _pipeline);
            }
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}