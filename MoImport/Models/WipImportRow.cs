using System;
using System.Globalization;

namespace MoImport.Models
{
    public sealed class WipImportRow
    {
        public int RowIndex { get; set; }

        public int SourceLineNumber { get; set; }

        public string SnStProp { get; set; }

        public string RouteFrom { get; set; }

        public string SnNo { get; set; }

        public string Model { get; set; }

        public string MoNo { get; set; }

        public string Lot { get; set; }

        public DateTime? IntputDatetime { get; set; }

        public DateTime ScanDatetime { get; set; }

        public string InvLocId { get; set; }

        public string Status { get; set; }

        public string Pn { get; set; }

        public string RouteFromDisplay => RouteFrom ?? "<NULL>";

        public string IntputDatetimeDisplay => IntputDatetime.HasValue
            ? IntputDatetime.Value.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)
            : "<NULL>";

        public string ScanDatetimeDisplay =>
            ScanDatetime.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
    }
}
