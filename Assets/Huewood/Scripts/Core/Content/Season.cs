namespace Huewood.Core
{
    // Chỉ thêm giá trị mới vào CUỐI danh sách, vì Unity lưu enum bằng số thứ tự.
    public enum Season { Spring, Summer, Autumn, Winter }

    public static class Seasons
    {
        public const int Count = 4;
        static readonly string[] names = { "Xuân", "Hạ", "Thu", "Đông" };
        static readonly string[] ids = { "spring", "summer", "autumn", "winter" };

        public static string Name(Season s) { return names[(int)s]; }

        // Dùng trong tên mốc: harvest_spring, season_summer...
        public static string Id(Season s) { return ids[(int)s]; }
    }
}
