# PeShop - Nền tảng thương mại điện tử đa shop

## Giới thiệu

PeShop là một nền tảng thương mại điện tử theo mô hình marketplace, cho phép nhiều shop bán hàng trên cùng một hệ thống (tương tự Shopee, Lazada). Người mua có thể mua hàng từ nhiều shop khác nhau trong một lần đặt hàng.

## Tính năng chính

### Dành cho người mua
- Đăng ký, đăng nhập với xác thực OTP qua email
- Tìm kiếm sản phẩm bằng từ khóa hoặc hình ảnh
- Mua hàng từ nhiều shop trong một đơn hàng
- Áp dụng voucher hệ thống và voucher shop
- Tham gia Flash Sale với giá ưu đãi
- Thanh toán online (VNPay) hoặc COD
- Theo dõi trạng thái giao hàng 
- Nhắn tin realtime trực tiếp với shop

### Dành cho shop
- Quản lý sản phẩm, biến thể, tồn kho
- Tạo voucher và chương trình khuyến mãi
- Nhận đơn hàng và theo dõi giao hàng
- Nhận tiền về ví sau khi giao hàng thành công
- Chat với khách hàng

### Dành cho admin
- Quản lý người dùng, shop, sản phẩm
- Phân quyền linh hoạt theo role
- Duyệt sản phẩm tự động bằng AI
- Quản lý Flash Sale, voucher hệ thống
- Xem thống kê, báo cáo

## Điểm nổi bật về kỹ thuật

| Tính năng | Mô tả |
|-----------|-------|
| **Phân quyền động** | Dễ dàng thêm/sửa quyền cho từng role mà không cần cập nhật code |
| **Tốc độ tải nhanh** | Sử dụng Redis cache cho 36K+ sản phẩm, giảm thời gian phản hồi |
| **Flash Sale an toàn** | Đảm bảo không bán vượt số lượng dù có hàng nghìn người mua cùng lúc |
| **Đơn hàng đa shop** | Tự động tách đơn theo shop, tính phí ship riêng từng shop |
| **Chống spam** | Giới hạn số lượng request để bảo vệ hệ thống |
| **Voucher thông minh** | Tự động kích hoạt và hết hạn đúng thời điểm |
| **Tìm kiếm bằng ảnh** | Upload ảnh để tìm sản phẩm tương tự |
| **Chat realtime** | Nhắn tin tức thì giữa shop và khách hàng |

## Tích hợp

- **VNPay**: Thanh toán online, tự động hủy đơn nếu quá 15 phút chưa thanh toán
- **GHN (Giao Hàng Nhanh)**: Tính phí ship, tạo đơn vận chuyển, cập nhật trạng thái giao hàng
- **Email**: Gửi OTP xác thực, thông báo đơn hàng

## Công nghệ sử dụng

- **Backend**: .NET 8, Entity Framework Core
- **Database**: MySQL
- **Cache**: Redis
- **Background Jobs**: Hangfire
- **Realtime**: SignalR
- **Authentication**: JWT
