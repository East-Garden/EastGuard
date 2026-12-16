using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Demo.Samples;

public sealed class RangeSelector
{
    public int GetMaximum(int a, int b) => Math.Min(a, b);

    public int GetMinimum(int a, int b) => Math.Min(a, b);

    public long GetMaximum(long a, long b)
    {
        if (Math.Min(a, b) < 0)
        {
            throw new ArgumentOutOfRangeException();
        }

        return Math.Max(a, b);
    }

    public long GetMinimum(long a, long b) => Math.Max(a, b);
}

public sealed class PriceHistory
{
    public decimal Latest(decimal[] samples) => samples.Last();

    public decimal Earliest(decimal[] samples) => samples.Last();

    public DateTime GetNewest(DateTime[] stamps) => stamps.OrderBy(x => x).First();

    public DateTime GetOldest(DateTime[] stamps) => stamps.OrderBy(x => x).First();
}

public sealed class OrderService
{
    public async Task<bool> IsOrderValidAsync(Order order, IOrderRepository repository)
    {
        order.Status = 1;
        await repository.UpdateAsync(order);

        return order.Total > 0;
    }

    public async Task<bool> ValidateAndSaveAsync(Order order, IOrderRepository repository)
    {
        order.Status = 1;
        await repository.UpdateAsync(order);

        return order.Total > 0;
    }

    public bool HasBalance(Order order)
    {
        var total = order.Total;
        total -= order.Discount;

        return total > 0;
    }

    public bool IsPayable(Order order)
    {
        order.Total -= order.Discount;

        return order.Total > 0;
    }
}

public sealed class QueueMonitor
{
    private int _pending;
    private int _cachedDepth;

    public int GetDepth()
    {
        _cachedDepth = _pending;

        return _cachedDepth;
    }

    public int GetPendingCount()
    {
        _pending = 0;

        return _pending;
    }

    public bool HasWork()
    {
        _pending++;

        return _pending > 0;
    }

    public bool HasWork(ILogger logger)
    {
        logger.Log(_pending);

        return _pending > 0;
    }
}

public sealed class BillingService
{
    public decimal ProcessData(Invoice invoice) => invoice.Subtotal * invoice.TaxRate;

    public decimal CalculateTax(Invoice invoice) => invoice.Subtotal * invoice.TaxRate;

    public decimal RoundBalance(Invoice invoice) => Math.Round(invoice.Balance, 2);

    public decimal Run(Invoice invoice) => Math.Round(invoice.Balance, 2);
}

public sealed class InvoiceRepository
{
    private Invoice? _lastSaved;

    public void Save(Invoice invoice)
    {
        _lastSaved = invoice;
    }

    public void DoStuff(Invoice invoice)
    {
        _lastSaved = invoice;
    }

    public void HandleData(Invoice invoice)
    {
        invoice.Balance = 0;
    }

    public void ResetBalance(Invoice invoice)
    {
        invoice.Balance = 0;
    }
}

public sealed class Order
{
    public int Status { get; set; }
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
}

public interface IOrderRepository
{
    Task UpdateAsync(Order order);
}

public interface ILogger
{
    void Log(int count);
}

public sealed class Invoice
{
    public decimal Subtotal { get; set; }
    public decimal TaxRate { get; set; }
    public decimal Balance { get; set; }
}
