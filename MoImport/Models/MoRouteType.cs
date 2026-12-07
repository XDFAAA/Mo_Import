using System;

namespace MoImport.Models
{
    public enum MoRouteType
    {
        Smt,
        Mi
    }

    public sealed class MoRouteMetadata
    {
        public static readonly MoRouteMetadata Smt = new MoRouteMetadata(
            MoRouteType.Smt,
            "SmtDb",
            "FIC_SMT_DB",
            "SMT 工令",
            maxSnLength: 40,
            maxPnLength: 30,
            maxModelLength: 50,
            maxMoNoLength: 10);

        public static readonly MoRouteMetadata Mi = new MoRouteMetadata(
            MoRouteType.Mi,
            "MiDb",
            "FIC_MI_DB",
            "MI 工令",
            maxSnLength: 60,
            maxPnLength: 50,
            maxModelLength: 50,
            maxMoNoLength: 10);

        private MoRouteMetadata(
            MoRouteType routeType,
            string connectionStringName,
            string databaseName,
            string displayName,
            int maxSnLength,
            int maxPnLength,
            int maxModelLength,
            int maxMoNoLength)
        {
            RouteType = routeType;
            ConnectionStringName = connectionStringName;
            DatabaseName = databaseName;
            DisplayName = displayName;
            MaxSnLength = maxSnLength;
            MaxPnLength = maxPnLength;
            MaxModelLength = maxModelLength;
            MaxMoNoLength = maxMoNoLength;
        }

        public MoRouteType RouteType { get; }

        public string ConnectionStringName { get; }

        public string DatabaseName { get; }

        public string DisplayName { get; }

        public string MoTableFullName => DatabaseName + ".dbo.MO";

        public string WipTableFullName => DatabaseName + ".dbo.WIP";

        public int MaxSnLength { get; }

        public int MaxPnLength { get; }

        public int MaxModelLength { get; }

        public int MaxMoNoLength { get; }
    }

    public static class MoRouteResolver
    {
        public static string NormalizeMoNo(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            return raw.Trim().Replace("\r", string.Empty).Replace("\n", string.Empty).ToUpperInvariant();
        }

        public static bool TryResolve(string normalizedMoNo, out MoRouteMetadata metadata)
        {
            metadata = null;
            if (string.IsNullOrEmpty(normalizedMoNo))
            {
                return false;
            }

            char prefix = char.ToUpperInvariant(normalizedMoNo[0]);
            if (prefix == 'A')
            {
                metadata = MoRouteMetadata.Smt;
                return true;
            }

            if (prefix == 'B')
            {
                metadata = MoRouteMetadata.Mi;
                return true;
            }

            return false;
        }
    }
}
