using ClosedXML.Excel;

namespace print_attestation.Services
{
    /// <summary>
    /// Service réutilisable pour convertir les cellules Excel en types .NET
    /// Supporte à la fois les numéros de colonne (int) et les lettres de colonne (string: A, B, AA, etc.)
    /// </summary>
    public class ExcelCellConverterService
    {
        private readonly IXLWorksheet _worksheet;
        private readonly int _currentRow;

        public ExcelCellConverterService(IXLWorksheet worksheet, int currentRow)
        {
            _worksheet = worksheet ?? throw new ArgumentNullException(nameof(worksheet));
            _currentRow = currentRow;
        }

        /// <summary>
        /// Convertit une lettre de colonne (A, B, AA, etc.) en numéro de colonne (1, 2, 27, etc.)
        /// </summary>
        private static int ColumnLetterToNumber(string columnLetter)
        {
            if (string.IsNullOrWhiteSpace(columnLetter))
                throw new ArgumentException("La lettre de colonne ne peut pas être vide", nameof(columnLetter));

            columnLetter = columnLetter.ToUpperInvariant().Trim();
            int result = 0;

            foreach (char c in columnLetter)
            {
                if (c < 'A' || c > 'Z')
                    throw new ArgumentException($"Caractère invalide '{c}' dans la lettre de colonne", nameof(columnLetter));

                result = result * 26 + (c - 'A' + 1);
            }

            return result;
        }

        // ===== DECIMAL =====

        /// <summary>
        /// Convertit une cellule en decimal nullable (par numéro de colonne)
        /// </summary>
        public decimal? TryDecimal(int col)
        {
            var cell = _worksheet.Cell(_currentRow, col);
            if (cell.IsEmpty())
                return null;

            if (cell.TryGetValue<decimal>(out var d))
                return d;

            var txt = cell.GetString().Trim().Replace(",", ".");
            if (decimal.TryParse(txt, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out d))
                return d;

            return null;
        }

        /// <summary>
        /// Convertit une cellule en decimal nullable (par lettre de colonne)
        /// Ex: TryDecimal("A"), TryDecimal("B"), TryDecimal("AA")
        /// </summary>
        public decimal? TryDecimal(string columnLetter)
        {
            return TryDecimal(ColumnLetterToNumber(columnLetter));
        }

        // ===== INT =====

        /// <summary>
        /// Convertit une cellule en int nullable (par numéro de colonne)
        /// </summary>
        public int? TryInt(int col)
        {
            var cell = _worksheet.Cell(_currentRow, col);
            if (cell.IsEmpty())
                return null;

            if (cell.TryGetValue<int>(out var i))
                return i;

            if (cell.TryGetValue<double>(out var d))
                return Convert.ToInt32(d);

            var txt = cell.GetString().Trim();
            if (int.TryParse(txt, out i))
                return i;

            return null;
        }

        /// <summary>
        /// Convertit une cellule en int nullable (par lettre de colonne)
        /// Ex: TryInt("A"), TryInt("B"), TryInt("AA")
        /// </summary>
        public int? TryInt(string columnLetter)
        {
            return TryInt(ColumnLetterToNumber(columnLetter));
        }

        // ===== BOOL =====

        /// <summary>
        /// Convertit une cellule en bool nullable (par numéro de colonne)
        /// Reconnaît : 1/0, true/false, oui/non (insensible à la casse)
        /// </summary>
        public bool? TryBool(int col)
        {
            var txt = _worksheet.Cell(_currentRow, col).GetString().Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(txt))
                return null;

            if (txt == "1" || txt == "true" || txt == "oui")
                return true;

            if (txt == "0" || txt == "false" || txt == "non")
                return false;

            return null;
        }

        /// <summary>
        /// Convertit une cellule en bool nullable (par lettre de colonne)
        /// Reconnaît : 1/0, true/false, oui/non (insensible à la casse)
        /// Ex: TryBool("A"), TryBool("B"), TryBool("AA")
        /// </summary>
        public bool? TryBool(string columnLetter)
        {
            return TryBool(ColumnLetterToNumber(columnLetter));
        }

        // ===== STRING =====

        /// <summary>
        /// Convertit une cellule en string trimé (ou null si vide) (par numéro de colonne)
        /// </summary>
        public string? TryString(int col)
        {
            var txt = _worksheet.Cell(_currentRow, col).GetString().Trim();
            if (string.IsNullOrWhiteSpace(txt))
                return null;

            return txt;
        }

        /// <summary>
        /// Convertit une cellule en string trimé (ou null si vide) (par lettre de colonne)
        /// Ex: TryString("A"), TryString("B"), TryString("AA")
        /// </summary>
        public string? TryString(string columnLetter)
        {
            return TryString(ColumnLetterToNumber(columnLetter));
        }

        /// <summary>
        /// Récupère une cellule en string trimé sans null-check (par numéro de colonne)
        /// </summary>
        public string GetString(int col)
        {
            return _worksheet.Cell(_currentRow, col).GetString().Trim();
        }

        /// <summary>
        /// Récupère une cellule en string trimé sans null-check (par lettre de colonne)
        /// Ex: GetString("A"), GetString("B"), GetString("AA")
        /// </summary>
        public string GetString(string columnLetter)
        {
            return GetString(ColumnLetterToNumber(columnLetter));
        }

        // ===== LONG =====

        /// <summary>
        /// Convertit une cellule en long nullable (par numéro de colonne)
        /// </summary>
        public long? TryLong(int col)
        {
            var cell = _worksheet.Cell(_currentRow, col);
            if (cell.IsEmpty())
                return null;

            if (cell.TryGetValue<long>(out var l))
                return l;

            if (cell.TryGetValue<double>(out var d))
                return Convert.ToInt64(d);

            var txt = cell.GetString().Trim();
            if (long.TryParse(txt, out l))
                return l;

            return null;
        }

        /// <summary>
        /// Convertit une cellule en long nullable (par lettre de colonne)
        /// Ex: TryLong("A"), TryLong("B"), TryLong("AA")
        /// </summary>
        public long? TryLong(string columnLetter)
        {
            return TryLong(ColumnLetterToNumber(columnLetter));
        }

        // ===== DOUBLE =====

        /// <summary>
        /// Convertit une cellule en double nullable (par numéro de colonne)
        /// </summary>
        public double? TryDouble(int col)
        {
            var cell = _worksheet.Cell(_currentRow, col);
            if (cell.IsEmpty())
                return null;

            if (cell.TryGetValue<double>(out var d))
                return d;

            var txt = cell.GetString().Trim().Replace(",", ".");
            if (double.TryParse(txt, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out d))
                return d;

            return null;
        }

        /// <summary>
        /// Convertit une cellule en double nullable (par lettre de colonne)
        /// Ex: TryDouble("A"), TryDouble("B"), TryDouble("AA")
        /// </summary>
        public double? TryDouble(string columnLetter)
        {
            return TryDouble(ColumnLetterToNumber(columnLetter));
        }

        // ===== DATETIME =====

        /// <summary>
        /// Convertit une cellule en DateTime nullable (par numéro de colonne)
        /// </summary>
        public DateTime? TryDateTime(int col)
        {
            var cell = _worksheet.Cell(_currentRow, col);
            if (cell.IsEmpty())
                return null;

            if (cell.TryGetValue<DateTime>(out var dt))
                return dt;

            var txt = cell.GetString().Trim();
            if (DateTime.TryParse(txt, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out dt))
                return dt;

            return null;
        }

        /// <summary>
        /// Convertit une cellule en DateTime nullable (par lettre de colonne)
        /// Ex: TryDateTime("A"), TryDateTime("B"), TryDateTime("AA")
        /// </summary>
        public DateTime? TryDateTime(string columnLetter)
        {
            return TryDateTime(ColumnLetterToNumber(columnLetter));
        }

        // ===== GUID =====

        /// <summary>
        /// Convertit une cellule en Guid nullable (par numéro de colonne)
        /// </summary>
        public Guid? TryGuid(int col)
        {
            var txt = TryString(col);
            if (string.IsNullOrWhiteSpace(txt))
                return null;

            if (Guid.TryParse(txt, out var guid))
                return guid;

            return null;
        }

        /// <summary>
        /// Convertit une cellule en Guid nullable (par lettre de colonne)
        /// Ex: TryGuid("A"), TryGuid("B"), TryGuid("AA")
        /// </summary>
        public Guid? TryGuid(string columnLetter)
        {
            return TryGuid(ColumnLetterToNumber(columnLetter));
        }

        // ===== RAW VALUE & EMPTY CHECK =====

        /// <summary>
        /// Récupère la valeur brute de la cellule (peut être vide) (par numéro de colonne)
        /// </summary>
        public object? GetRawValue(int col)
        {
            return _worksheet.Cell(_currentRow, col).Value;
        }

        /// <summary>
        /// Récupère la valeur brute de la cellule (peut être vide) (par lettre de colonne)
        /// Ex: GetRawValue("A"), GetRawValue("B"), GetRawValue("AA")
        /// </summary>
        public object? GetRawValue(string columnLetter)
        {
            return GetRawValue(ColumnLetterToNumber(columnLetter));
        }

        /// <summary>
        /// Vérifie si une cellule est vide (par numéro de colonne)
        /// </summary>
        public bool IsEmpty(int col)
        {
            return _worksheet.Cell(_currentRow, col).IsEmpty();
        }

        /// <summary>
        /// Vérifie si une cellule est vide (par lettre de colonne)
        /// Ex: IsEmpty("A"), IsEmpty("B"), IsEmpty("AA")
        /// </summary>
        public bool IsEmpty(string columnLetter)
        {
            return IsEmpty(ColumnLetterToNumber(columnLetter));
        }
    }
}
