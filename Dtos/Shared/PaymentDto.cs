using PeShop.Dtos.Responses;

namespace PeShop.Dtos.Shared
{
    public class PaymentInformationDto
    {
        public string OrderType { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string OrderID { get; set; } = string.Empty;
        public string ReadOrdIds { get; set; } = string.Empty;
        public string RecipientName { get; set; } = string.Empty;
        // public string Phone { get; set; } = string.Empty;
        // public string Address { get; set; } = string.Empty;
        // public string VoucherCode { get; set; } = string.Empty;
    }

    public class PaymentResponseDto
    {
        public string OrderDescription { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;
        public string OrderId { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string PaymentId { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string Token { get; set; } = string.Empty;
        public string VnPayResponseCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }
}
