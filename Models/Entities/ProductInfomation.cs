using System;
using System.Collections.Generic;

namespace PeShop.Models.Entities;

public partial class ProductInfomation
{
    public int Id { get; set; }

    public DateTime? CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public string? Name { get; set; }

    public string? Value { get; set; }

    public string? ProductId { get; set; }

    public virtual Product? Product { get; set; }
}
