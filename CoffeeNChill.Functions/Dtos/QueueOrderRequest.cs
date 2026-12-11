using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CoffeeNChill.Functions.Validation;
using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Functions.Dtos
{
    public sealed class QueueOrderRequest
    {
        [Required(ErrorMessage = "OrderId is required.")]
        [StringLength(64, MinimumLength = 5, ErrorMessage = "OrderId must be between 5 and 64 characters.")]
        public string? OrderId { get; set; }

        [Required(ErrorMessage = "CustomerName is required.")]
        [StringLength(120, MinimumLength = 1, ErrorMessage = "CustomerName must be between 1 and 120 characters.")]
        public string? CustomerName { get; set; }

        [Required(ErrorMessage = "SelectedItemSKUs is required.")]
        [MinLength(1, ErrorMessage = "An order must contain at least one item SKU.")]
        public List<string>? SelectedItemSKUs { get; set; }

        [Range(typeof(double), "0.01", "100000.00", ErrorMessage = "TotalPrice must be greater than zero.")]
        public double TotalPrice { get; set; }

        public DateTimeOffset? OrderTimestamp { get; set; }
    }
}