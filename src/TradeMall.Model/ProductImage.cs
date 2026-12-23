namespace TradeMall.Model
{
    /// <summary>
    /// 产品图片实体（一个产品对应多张图片）
    /// </summary>
    public class ProductImage
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ImageUrl { get; set; }
        public string AltText { get; set; }
        public int SortOrder { get; set; }
    }
}
