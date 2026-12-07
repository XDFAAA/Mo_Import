using System;

namespace MoImport.Models
{
    public sealed class MoMasterRecord
    {
        public string MoNo { get; set; }

        public string Lot { get; set; }

        public string Model { get; set; }

        public DateTime? KeyinDate { get; set; }

        public string FicSku { get; set; }
    }
}
