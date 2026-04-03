using PeShop.Services.Interfaces;
using PeShop.Dtos.Requests;
using PeShop.Dtos.Responses;
using PeShop.Data.Repositories.Interfaces;
using PeShop.Models.Entities;
using PeShop.Exceptions;
using PeShop.Dtos.Shared;
using PeShop.Models.Enums;
namespace PeShop.Services
{
    public class CartService : ICartService
    {
        private readonly ICartRepository _cartRepository;
        private readonly IVariantValueRepository _variantValueRepository;
        private readonly IVariantRepository _variantRepository;
        private readonly IProductRepository _productRepository;
        private readonly IFlashSaleRepository _flashSaleRepository;
        public CartService(ICartRepository cartRepository, IVariantValueRepository variantValueRepository, IVariantRepository variantRepository, IProductRepository productRepository, IFlashSaleRepository flashSaleRepository)
        {
            _cartRepository = cartRepository;
            _variantValueRepository = variantValueRepository;
            _variantRepository = variantRepository;
            _productRepository = productRepository;
            _flashSaleRepository = flashSaleRepository;
        }
        public async Task<List<CartResponse>> GetCartAsync(string userId)
        {
            var carts = await _cartRepository.GetCartAsync(userId) ?? new List<Cart>();
            
            var cartResponses = new List<CartResponse>();
            
            foreach (var cart in carts)
            {
                var cartResponse = new CartResponse
                {
                    CartId = cart.Id,
                    ShopId = cart.Product?.ShopId ?? string.Empty,
                    ShopName = cart.Product?.Shop?.Name ?? string.Empty,
                    Price = cart.Price ?? 0,
                    Quantity = cart.Quantity ?? 0,
                    Slug = cart.Product?.Slug ?? string.Empty,
                    ProductId = cart.ProductId ?? string.Empty,
                    ProductName = cart.Product?.Name ?? string.Empty,
                    ProductImage = cart.Product?.ImgMain ?? string.Empty,
                    VariantId = cart.VariantId?.ToString() ?? null,
                    VariantStatus = cart.Variant?.Status ?? null,
                    VariantValues = GetVariantValues(cart.Variant)
                };
                
                cartResponses.Add(cartResponse);
            }
            
            return cartResponses;
        }
        
        private List<VariantValueForCartDto> GetVariantValues(Variant? variant)
        {
            var variantValues = new List<VariantValueForCartDto>();
            
            if (variant?.VariantValues == null || !variant.VariantValues.Any())
                return variantValues;
            
            foreach (var variantValue in variant.VariantValues)
            {
                if (variantValue?.PropertyValue == null) continue;
                
                var variantValueForCart = new VariantValueForCartDto
                {
                    PropertyValue = new PropertyValueForCartDto
                    {
                        Value = variantValue.PropertyValue.Value ?? string.Empty,
                        ImgUrl = variantValue.PropertyValue.ImgUrl ?? string.Empty,
                        Level = variantValue.PropertyValue.Level
                    },
                    Property = new PropertyForCartDto
                    {
                        Name = variantValue.PropertyValue.PropertyProduct?.Name ?? string.Empty
                    }
                };
                
                variantValues.Add(variantValueForCart);
            }
                
            return variantValues;
        }
        public async Task<Dictionary<string, int>> AddCartAsync(CartRequest request, string userId)
        {
            decimal unitPrice = 0;
            Variant? variant = null;
            Product? product = null;

            // Lấy giá từ database (Product hoặc Variant)
            if (request.VariantId != null)
            {
                variant = await _variantRepository.GetVariantByIdAsync(request.VariantId.Value.ToString());
                if (variant == null || variant.Status != VariantStatus.Show)
                {
                    throw new BadRequestException("Biến thể sản phẩm không khả dụng");
                }
                unitPrice = variant.Price ?? 0;
            }
            else
            {
                product = await _productRepository.GetProductByIdAsync(request.ProductId);
                if (product == null)
                {
                    throw new NotFoundException("Sản phẩm không tồn tại");
                }
                unitPrice = product.Price ?? 0;
            }

            // Validate giá > 0
            if (unitPrice <= 0)
            {
                throw new BadRequestException("Giá sản phẩm không hợp lệ");
            }

            // Kiểm tra Flash Sale và tính giá Flash Sale nếu có
            var productId = request.ProductId;
            var hasFlashSale = await _flashSaleRepository.HasFlashSalesForProductsAsync(new List<string> { productId });
            if (hasFlashSale.ContainsKey(productId) && hasFlashSale[productId])
            {
                var flashSaleDiscounts = await _flashSaleRepository.GetFlashSaleDiscountsForProductsAsync(new List<string> { productId });
                if (flashSaleDiscounts.ContainsKey(productId))
                {
                    var percentDecrease = flashSaleDiscounts[productId];
                    unitPrice = unitPrice * (100 - percentDecrease) / 100m;
                }
            }

            var existingCarts = await _cartRepository.GetCartAsync(userId) ?? new List<Cart>();
            Cart? existingCart=null;
            if(request.VariantId != null){
                 // thêm vào giỏ hàng có variant
                Console.WriteLine("thêm vào giỏ hàng có variant");
                existingCart = existingCarts.FirstOrDefault(c =>
                c.ProductId == request.ProductId && c.VariantId == request.VariantId);

            }
            else{
               // thêm vào giỏ hàng mà không có variant
                Console.WriteLine("thêm vào giỏ hàng mà không có variant");
                existingCart = existingCarts.FirstOrDefault(c =>
                c.ProductId == request.ProductId);
            }
            
            if (existingCart != null)
            {
                existingCart.Quantity = (existingCart.Quantity ?? 0) + request.Quantity;
                // Tính lại giá dựa trên unit price và quantity mới
                existingCart.Price = unitPrice * existingCart.Quantity;
                existingCart.UpdatedAt = DateTime.Now;
                
                await _cartRepository.UpdateCartAsync(existingCart);
            }
            else
            {
                var newCart = new Cart
                {
                    Id = Guid.NewGuid().ToString(),
                    ProductId = request.ProductId,
                    VariantId = request.VariantId ?? null,
                    Quantity = request.Quantity,
                    Price = unitPrice * request.Quantity,
                    UserId = userId,
                    CreatedAt = DateTime.Now,
                    UpdatedAt = DateTime.Now
                };
                
                await _cartRepository.AddCartAsync(newCart, userId);
            }            
            var allUserCarts = await _cartRepository.GetCartAsync(userId) ?? new List<Cart>();
            var totalQuantity = allUserCarts.Sum(c => c.Quantity ?? 0);
            
            return new Dictionary<string, int> 
            { 
                { "totalCart", totalQuantity } 
            };
        }
        public async Task<CartResponse> UpdateCartAsync(string cartId, int quantity, string userId)
        {
            var cart = await _cartRepository.GetCartByIdAsync(cartId);
            if (cart == null)
            {
                throw new NotFoundException("Sản phẩm không tồn tại trong giỏ hàng");
            }

            if (cart.UserId != userId)
            {
                throw new ForBidenException("Bạn không có quyền cập nhật sản phẩm này");
            }

            if (quantity <= 0)
            {
                throw new BadRequestException("Số lượng phải lớn hơn 0");
            }

            // Lấy lại giá unit price để tính lại giá khi update quantity
            decimal unitPrice = 0;
            if (cart.VariantId != null)
            {
                var variant = await _variantRepository.GetVariantByIdAsync(cart.VariantId.Value.ToString());
                if (variant != null)
                {
                    unitPrice = variant.Price ?? 0;
                }
            }
            else
            {
                var product = await _productRepository.GetProductByIdAsync(cart.ProductId ?? string.Empty);
                if (product != null)
                {
                    unitPrice = product.Price ?? 0;
                }
            }

            // Kiểm tra Flash Sale nếu có
            if (!string.IsNullOrEmpty(cart.ProductId))
            {
                var hasFlashSale = await _flashSaleRepository.HasFlashSalesForProductsAsync(new List<string> { cart.ProductId });
                if (hasFlashSale.ContainsKey(cart.ProductId) && hasFlashSale[cart.ProductId])
                {
                    var flashSaleDiscounts = await _flashSaleRepository.GetFlashSaleDiscountsForProductsAsync(new List<string> { cart.ProductId });
                    if (flashSaleDiscounts.ContainsKey(cart.ProductId))
                    {
                        var percentDecrease = flashSaleDiscounts[cart.ProductId];
                        unitPrice = unitPrice * (100 - percentDecrease) / 100m;
                    }
                }
            }

            // Validate giá > 0
            if (unitPrice <= 0)
            {
                throw new BadRequestException("Giá sản phẩm không hợp lệ");
            }

            cart.Quantity = quantity;
            cart.Price = unitPrice * quantity;
            cart.UpdatedAt = DateTime.Now;

            var updatedCart = await _cartRepository.UpdateCartAsync(cart);
            if (updatedCart == null)
            {
                throw new BadRequestException("Cập nhật giỏ hàng thất bại");
            }

            return new CartResponse
            {
                ShopId = updatedCart.Product?.ShopId ?? string.Empty,
                ShopName = updatedCart.Product?.Shop?.Name ?? string.Empty,
                Slug = updatedCart.Product?.Slug ?? string.Empty,
                Price = updatedCart.Price ?? 0,
                Quantity = updatedCart.Quantity ?? 0,
                ProductId = updatedCart.ProductId ?? string.Empty,
                ProductName = updatedCart.Product?.Name ?? string.Empty,
                ProductImage = updatedCart.Product?.ImgMain ?? string.Empty,
                VariantId = updatedCart.VariantId?.ToString() ?? null,
                VariantStatus = updatedCart.Variant?.Status ?? null,
                VariantValues = GetVariantValues(updatedCart.Variant)
            };
        }

        public async Task<string> DeleteCartAsync(string cartId, string userId)
        {
            var cart = await _cartRepository.GetCartByIdAsync(cartId);
            if (cart == null)
            {
                throw new NotFoundException("Sản phẩm không tồn tại trong giỏ hàng");
            }

            if (cart.UserId != userId)
            {
                throw new ForBidenException("Bạn không có quyền xóa sản phẩm này");
            }

            var result = await _cartRepository.DeleteCartAsync(cartId);
            if (result == null)
            {
                throw new BadRequestException("Xóa sản phẩm khỏi giỏ hàng thất bại");
            }

            return "Xóa sản phẩm khỏi giỏ hàng thành công";
        }

        public async Task<string> ClearCartAsync(string userId)
        {
            var result = await _cartRepository.ClearCartAsync(userId);
            if (!result)
            {
                throw new BadRequestException("Xóa giỏ hàng thất bại");
            }

            return "Xóa toàn bộ giỏ hàng thành công";
        }

        public async Task<Dictionary<string, int>> GetCartCountAsync(string userId)
        {
            var carts = await _cartRepository.GetCartAsync(userId) ?? new List<Cart>();
            var totalQuantity = carts.Sum(c => c.Quantity ?? 0);
            var totalItems = carts.Count;

            return new Dictionary<string, int>
            {
                { "totalQuantity", totalQuantity },
                { "totalItems", totalItems }
            };
        }
    }
}