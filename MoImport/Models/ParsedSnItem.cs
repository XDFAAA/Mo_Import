namespace MoImport.Models
{
    public sealed class ParsedSnItem
    {
        public ParsedSnItem(int lineNumber, string rawValue, string snNo, bool isBlankLine)
        {
            LineNumber = lineNumber;
            RawValue = rawValue ?? string.Empty;
            SnNo = snNo ?? string.Empty;
            IsBlankLine = isBlankLine;
        }

        public int LineNumber { get; }

        public string RawValue { get; }

        public string SnNo { get; }

        public bool IsBlankLine { get; }
    }
}
