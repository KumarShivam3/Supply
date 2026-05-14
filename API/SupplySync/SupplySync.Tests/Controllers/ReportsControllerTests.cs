// ============================================================
//  FILE 19 — ReportsController
//  Method tested: ProcurementSpending()
// ============================================================
//
//  ReportsController queries AppDbContext directly (no service
//  layer), so we use an in-memory EF Core database for testing.
//
//  NuGet packages required:
//    Microsoft.EntityFrameworkCore.InMemory
// ============================================================

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using SupplySync.API.Controllers;
using SupplySync.API.Data;
using SupplySync.API.Models;

namespace SupplySync.Tests.Controllers;

[TestFixture]
public class ReportsControllerTests
{
    private AppDbContext _context;
    private ReportsController _controller;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new AppDbContext(options);
        _controller = new ReportsController(_context);
    }

    [TearDown]
    public void TearDown() => _context.Dispose();

    // ── helpers ──────────────────────────────────────────────

    private Vendor CreateVendor(string name)
    {
        var vendor = new Vendor
        {
            VendorCode = "VEN-001",
            CompanyName = name,
            UserId = "vendor-user-" + Guid.NewGuid(),
            Status = VendorStatus.Approved
        };
        _context.Vendors.Add(vendor);
        _context.SaveChanges();
        return vendor;
    }

    private PurchaseOrder CreatePO(int vendorId, int contractId)
    {
        var po = new PurchaseOrder
        {
            PONumber = "PO-TEST-001",
            VendorId = vendorId,
            ContractId = contractId,
            Status = POStatus.Delivered,
            CreatedByUserId = "user-po",
            ExpectedDeliveryDate = DateTime.UtcNow.AddDays(-5)
        };
        _context.PurchaseOrders.Add(po);
        _context.SaveChanges();
        return po;
    }

    // ─────────────────────────────────────────────────────────

    [Test]
    public async Task ProcurementSpending_ReturnsOnlyApprovedInvoices()
    {
        // Arrange
        var vendor = CreateVendor("Acme Corp");
        var contract = new Contract
        {
            ContractNumber = "CON-001",
            VendorId = vendor.Id,
            Status = ContractStatus.Active,
            CreatedByUserId = "user-po",
            StartDate = DateTime.UtcNow.AddMonths(-6),
            EndDate = DateTime.UtcNow.AddMonths(6)
        };
        _context.Contracts.Add(contract);
        _context.SaveChanges();

        var po = CreatePO(vendor.Id, contract.Id);

        var gr = new GoodsReceipt
        {
            GRNumber = "GR-001",
            PurchaseOrderId = po.Id,
            Status = GoodsReceiptStatus.Accepted,
            ReceivedByUserId = "user-wm"
        };
        _context.GoodsReceipts.Add(gr);
        _context.SaveChanges();

        // Approved invoice — should appear in results
        var approvedInvoice = new Invoice
        {
            InvoiceNumber = "INV-001",
            VendorId = vendor.Id,
            PurchaseOrderId = po.Id,
            GoodsReceiptId = gr.Id,
            TotalAmount = 5000m,
            Status = InvoiceStatus.Approved,
            SubmittedAt = DateTime.UtcNow
        };

        // Submitted invoice — should NOT appear
        var submittedInvoice = new Invoice
        {
            InvoiceNumber = "INV-002",
            VendorId = vendor.Id,
            PurchaseOrderId = po.Id,
            GoodsReceiptId = gr.Id,
            TotalAmount = 1000m,
            Status = InvoiceStatus.Submitted,
            SubmittedAt = DateTime.UtcNow
        };

        _context.Invoices.AddRange(approvedInvoice, submittedInvoice);
        _context.SaveChanges();

        // Act
        var result = await _controller.ProcurementSpending();

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var ok = (OkObjectResult)result;
        Assert.That(ok.Value, Is.Not.Null);

        // Use reflection to inspect anonymous type
        var value = ok.Value!;
        var total = (decimal)value.GetType().GetProperty("total")!.GetValue(value)!;
        var records = (System.Collections.IList)value
            .GetType().GetProperty("records")!.GetValue(value)!;

        Assert.That(total, Is.EqualTo(5000m));   // only approved
        Assert.That(records, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ProcurementSpending_WhenNoApprovedInvoices_ReturnsTotalZero()
    {
        // Arrange — no invoices seeded

        // Act
        var result = await _controller.ProcurementSpending();

        // Assert
        Assert.That(result, Is.InstanceOf<OkObjectResult>());
        var ok = (OkObjectResult)result;
        var value = ok.Value!;
        var total = (decimal)value.GetType().GetProperty("total")!.GetValue(value)!;

        Assert.That(total, Is.EqualTo(0m));
    }
}
