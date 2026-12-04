using CsvHelper;
using CsvHelper.Configuration;
using CsvHelper.TypeConversion;
using BitCraft.Spacetime;

namespace HexGridUtil
{
    public class HexDirectionConverter : DefaultTypeConverter
    {
        public override string ConvertToString(object value, IWriterRow row, MemberMapData memberMapData)
        {
            HexDirection hexDirection = (HexDirection) value;
            int intValue = (int) hexDirection;
            string result = intValue.ToString();

            return result;
        }

        public override object ConvertFromString(string text, IReaderRow row, MemberMapData memberMapData)
        {
            int intValue = int.Parse(text);
            HexDirection hexDirection = (HexDirection) intValue;

            return hexDirection;
        }
    }
}