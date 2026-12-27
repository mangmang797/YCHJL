using System.Globalization;

namespace ExampleYCHJL
{

    /// <summary>
    /// CSV 行数据包装，提供安全取值与类型转换
    /// </summary>
    public sealed class CsvRow
    {
        private readonly Dictionary<string, int> _headerMap;
        private readonly string[] _fields;

        public CsvRow(Dictionary<string, int> headerMap, string[] fields)
        {
            _headerMap = headerMap;
            _fields = fields;
        }

        /// <summary>
        /// 获取字符串
        /// </summary>
        public string GetString(string header, string defaultValue = "")
        {
            if (_headerMap.TryGetValue(header, out int idx) && idx < _fields.Length)
            {
                return _fields[idx].Trim();
            }
            return defaultValue;
        }

        /// <summary>
        /// 获取 int
        /// </summary>
        public int GetInt(string header, int defaultValue = 0)
        {
            var raw = GetString(header);
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : defaultValue;
        }

        /// <summary>
        /// 获取 byte
        /// </summary>
        public byte GetByte(string header, byte defaultValue = 0)
        {
            var raw = GetString(header);
            return byte.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out byte v) ? v : defaultValue;
        }

        /// <summary>
        /// 获取 float (支持 InvariantCulture 避免跨区域小数点问题)
        /// </summary>
        public float GetFloat(string header, float defaultValue = 0f)
        {
            var raw = GetString(header);
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : defaultValue;
        }

        /// <summary>
        /// 获取 double
        /// </summary>
        public double GetDouble(string header, double defaultValue = 0.0)
        {
            var raw = GetString(header);
            return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : defaultValue;
        }

        /// <summary>
        /// 获取 bool
        /// </summary>
        public bool GetBool(string header, bool defaultValue = false)
        {
            var raw = GetString(header);
            return bool.TryParse(raw, out bool v) ? v : defaultValue;
        }

        /// <summary>
        /// 解析枚举值（忽略大小写）
        /// </summary>
        public TEnum GetEnum<TEnum>(string header, TEnum defaultValue = default) where TEnum : struct, Enum
        {
            var raw = GetString(header);
            return Enum.TryParse(raw, true, out TEnum result) ? result : defaultValue;
        }

        /// <summary>
        /// 解析按指定分隔符分割的 Flags 位枚举（忽略大小写）
        /// 如 "Warrior|Mage" 或 "Warrior,Mage"
        /// </summary>
        public TEnum GetFlagsEnum<TEnum>(string header, char flagSeparator = '|', TEnum defaultValue = default) where TEnum : struct, Enum
        {
            var raw = GetString(header);
            if (string.IsNullOrWhiteSpace(raw)) return defaultValue;

            // 如果包含分隔符，用 ',' 替换为 Enum.TryParse 默认支持的逗号格式解析
            string formatted = flagSeparator == ',' ? raw : raw.Replace(flagSeparator, ',');
            return Enum.TryParse(formatted, true, out TEnum result) ? result : defaultValue;
        }
    }

    /// <summary>
    /// 通用轻量级 CSV 读取辅助类
    /// </summary>
    public static class CsvReaderHelper
    {
        /// <summary>
        /// 从 TextReader 流中逐行读取解析
        /// </summary>
        /// <param name="reader">文本流</param>
        /// <param name="separator">列分隔符，默认为逗号 ','</param>
        /// <param name="commentPrefix">注释行前缀，默认为 '#'</param>
        public static IEnumerable<CsvRow> ReadRows(TextReader reader, char separator = '¦', string commentPrefix = "#")
        {
            string? headerLine = reader.ReadLine();
            if (string.IsNullOrWhiteSpace(headerLine))
                yield break;

            string[] headers = headerLine.Split(separator);
            var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < headers.Length; i++)
            {
                headerMap[headers[i].Trim()] = i;
            }

            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (!string.IsNullOrEmpty(commentPrefix) && line.TrimStart().StartsWith(commentPrefix))
                    continue;

                string[] fields = line.Split(separator);
                yield return new CsvRow(headerMap, fields);
            }
        }

        /// <summary>
        /// 从字符串文本中逐行读取解析
        /// </summary>
        public static IEnumerable<CsvRow> ReadRowsFromText(string csvText, char separator = '¦', string commentPrefix = "#")
        {
            using var reader = new StringReader(csvText);
            foreach (var row in ReadRows(reader, separator, commentPrefix))
            {
                yield return row;
            }
        }
    }
}
