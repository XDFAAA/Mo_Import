namespace MoImport.Models
{
    public sealed class ValidationIssue
    {
        public ValidationIssue(int? lineNumber, string content, string category, string message)
        {
            LineNumber = lineNumber;
            Content = content ?? string.Empty;
            Category = category ?? string.Empty;
            Message = message ?? string.Empty;
        }

        public int Index { get; set; }

        public int? LineNumber { get; }

        public string LineNumberDisplay => LineNumber.HasValue ? LineNumber.Value.ToString() : "-";

        public string Content { get; }

        public string Category { get; }

        public string Message { get; }
    }
}
