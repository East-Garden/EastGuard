using EastGuard.Analysis.Rules;
using EastGuard.Cli.Catalog;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Tests;

public sealed class ReviewTests
{
    [Theory]
    [InlineData("DOK-06",
        "// TODO remove",
        "// Done remove")]
    [InlineData("DOK-02",
        "// Arrange",
        "// Sets an initial value")]
    [InlineData("TEST-11",
        "class C { [Fact] public void Run() { // Act\nRun(); } }",
        "class C { [Fact] public void Run() { // Save the record\nRun(); } }")]
    [InlineData("FMT-01",
        "class C { void Run() {\nRun();\n} }",
        "class C\n{\n    void Run()\n    {\nRun();\n}\n}")]
    [InlineData("FMT-08",
        "class C { void Run() { Run();\nif (ok) { Run(); } } }",
        "class C { void Run() { Run();\n\nif (ok) { Run(); } } }")]
    [InlineData("FMT-04",
        "class C { void Run(int a,\nint b) {} }",
        "class C { void Run(\nint a,\nint b) {} }")]
    [InlineData("FMT-05",
        "class C { void Run() { Run(a,b,\nc); } }",
        "class C { void Run() { Run(a,\nb); } }")]
    [InlineData("FMT-06",
        "class C { void Run() { var x = new C { A=1, B=2 }; } }",
        "class C { void Run() { var x = new C { A=1,\n B=2 }; } }")]
    [InlineData("STR-01",
        "class C { public int Id {get;} private int _x; }",
        "class C { private int _x; public int Id {get;} }")]
    [InlineData("STR-02",
        "class C { private void A() {} public void B() {} }",
        "class C { public void B() {} private void A() {} }")]
    [InlineData("STR-09",
        "class C { int A {get;} int Id {get;} }",
        "class C { int Id {get;} int A {get;} }")]
    [InlineData("STR-07",
        "class A {} class B {}",
        "class A {} ")]
    [InlineData("STR-06",
        "global using Example;",
        "global using Xunit;")]
    [InlineData("FMT-10",
        "class C { [Key]\n\npublic int Id {get;} }",
        "class C { [Key]\npublic int Id {get;} }")]
    [InlineData("MET-02",
        "class C { void Run() { Run(a.Id,a.Name); } }",
        "class C { void Run() { Run(a.Id,b.Name); } }")]
    [InlineData("MET-04",
        "class C { void Run() { Run(Get()); } }",
        "class C { void Run() { Run(item.Id); } }")]
    [InlineData("LINQ-03",
        "class C { void Run() { xs.Select(x => { Run(); return x; }); } }",
        "class C { void Run() { xs.Select(x => { return x; }); } }")]
    [InlineData("LINQ-01",
        "class C { void Run() { xs.Where(x => x.A && x.B); } }",
        "class C { void Run() { xs.Where(x => x.A); } }")]
    [InlineData("LINQ-02",
        "class C { void Run() { xs.ToList().Select(x => x); } }",
        "class C { void Run() { xs.Select(x => x); } }")]
    [InlineData("LINQ-04",
        "class C { void Run() { xs.Where(x => map.ContainsKey(x)); } }",
        "class C { void Run() { xs.Where(x => x.Active); } }")]
    [InlineData("ASYNC-03",
        "class C { void Run() { Task.WhenAll(tasks); } }",
        "class C { void Run() { service.Execute(tasks); } }")]
    [InlineData("FEL-04",
        "class C { void Run() { ArgumentNullException.ThrowIfNull(x); } }",
        "class C { void Run() { ArgumentNullException.Check(x); } }")]
    [InlineData("CS-05",
        "class C { void Run() { xs.Select(x => new { x.Id }).Where(x => x.Id > 0); } }",
        "class C { void Run() { xs.Select(x => new Item(x.Id)).Where(x => x.Id > 0); } }")]
    [InlineData("FL-03",
        "class C { void Run() { var x = a ? b ? c : d : e; } }",
        "class C { void Run() { var x = a ? b : e; } }")]
    [InlineData("NULL-01",
        "class C { void Run() { var x = a == null ? b : a; } }",
        "class C { void Run() { var x = a == null ? b : c; } }")]
    [InlineData("FL-04",
        "class C { void Run() { if (x==1) return; else if (x==2) return; } }",
        "class C { void Run() { if (x==1) return; else if (y==2) return; } }")]
    [InlineData("FL-05",
        "class C { void Run() { if (null == x) return; } }",
        "class C { void Run() { if (x == null) return; } }")]
    [InlineData("CS-01",
        "class C { void Run() { if (a is C) Run((C)a); } }",
        "class C { void Run() { if (a is C) Run((C)b); } }")]
    [InlineData("CS-09",
        "class C { void Run() { Run(true); } }",
        "class C { void Run() { Run(enabled: true); } }")]
    [InlineData("NULL-02",
        "class C { void Run() { Run(x!); } }",
        "class C { void Run() { Run(!x); } }")]
    [InlineData("NAM-04",
        "class C { void Run() { Run(x => items.Select(y => y.Id)); } }",
        "class C { void Run() { Run(x => items.Select(item => item.Id)); } }")]
    [InlineData("FEL-01",
        "class C { void Run() { try {} catch(Exception e) when (e.Message == \"bad\") {} } }",
        "class C { void Run() { try {} catch(Exception e) when (e.Code == \"bad\") {} } }")]
    [InlineData("FEL-02",
        "class C { void Run() { try {} catch(Exception e) { Show(e.Message); } } }",
        "class C { void Run() { try {} catch(Exception e) { Log(e.Message); } } }")]
    [InlineData("FEL-03",
        "class C { void Run() { try {} catch { LogError(); throw; } } }",
        "class C { void Run() { try {} catch { LogError(); return; } } }")]
    [InlineData("FEL-07",
        "class C { void Run() { try {} catch(Exception e) when (e.InnerException != null) {} } }",
        "class C { void Run() { try {} catch(Exception e) when (e.Data != null) {} } }")]
    [InlineData("FEL-08",
        "class C { void Run() { throw new Exception(\"bad\"); } }",
        "class C { void Run() { throw new Exception(message); } }")]
    [InlineData("KF-13",
        "class C { int P { set { a=value; b=value; } } }",
        "class C { int P { set { a=value;  } } }")]
    [InlineData("VAR-02",
        "class C { int[] P {get;} = new int[] {1}; }",
        "class C { int[] P {get;} = [1]; }")]
    [InlineData("NAM-09",
        "class C { void Run() { foreach (var item in Item) {} } }",
        "class C { void Run() { foreach (var item in Items) {} } }")]
    [InlineData("MET-05",
        "class C { void M(int a,int b,int c,int d) {} }",
        "class C { void M(int a,int b,int c) {} }")]
    [InlineData("DRY-02",
        "class C { void M(bool save) { if(save) Store(); } }",
        "class C { void M(bool save) { Store(save); } }")]
    [InlineData("CS-02",
        "class C { public (int,int) Get() => (1,2); }",
        "class C { private (int,int) Get() => (1,2); }")]
    [InlineData("CS-03",
        "class C { void Read(out int i) {i=1;} }",
        "class C { bool TryRead(out int i) {i=1;return true;} }")]
    [InlineData("CS-04",
        "class C { static void Run(this C c) {} }",
        "class C { static void Run(C c) {} }")]
    [InlineData("ASYNC-02",
        "class C { private void M(CancellationToken token=default) {} }",
        "class C { private void M(CancellationToken token) {} }")]
    [InlineData("ASYNC-04",
        "class C { void M(CancellationToken token) { while(ok) Run(); } }",
        "class C { void M(CancellationToken token) { while(ok) token.ThrowIfCancellationRequested(); } }")]
    [InlineData("NULL-03",
        "class C { int[]? Get() => null; }",
        "class C { int[] Get() => []; }")]
    [InlineData("DB-03",
        "class ItemRepository { void Write() { db.SaveChanges(); db.SaveChanges(); } }",
        "class ItemRepository { void Write() { db.SaveChanges(); } }")]
    [InlineData("DB-05",
        "class ItemRepository { void Write() { db.Add(x); } }",
        "class ItemRepository { void Write() { db.Add(x); db.SaveChanges(); } }")]
    [InlineData("DB-06",
        "class ItemRepository { void Update() { item.IsModified=true; } }",
        "class ItemRepository { void Update() { item.Name=true; } }")]
    [InlineData("DB-08",
        "interface IItemRepository { Item? GetById(int id); }",
        "interface IItemRepository { Item? FindById(int id); }")]
    [InlineData("DB-09",
        "interface IItemRepository { Item Get(int id); }",
        "interface IItemRepository { Item GetById(int id); }")]
    [InlineData("LINQ-06",
        "interface IItemRepository { Task<List<Item>> GetAll(); }",
        "interface IItemRepository { Task<IReadOnlyList<Item>> GetAll(); }")]
    [InlineData("FEL-05",
        "class C { void M() { if(a) throw new A(); if(b) throw new B(); } }",
        "class C { void M() { if(a) throw new A();  } }")]
    [InlineData("DOK-04",
        "class C { /// <summary>Reads</summary>\npublic void Read() {} }",
        "interface C { /// <summary>Reads</summary>\npublic void Read() {} }")]
    [InlineData("DOK-05",
        "class C { public void M() { throw new Exception(); } }",
        "class C { private void M() { throw new Exception(); } }")]
    [InlineData("DRY-06",
        "class ApiClient { Task SendAsync() => Send(); }",
        "class ApiClient { Task GetAsync() => Send(); }")]
    [InlineData("EF-08",
        "interface IItemRepository { void Update(ItemEntity item); }",
        "interface IItemRepository { void Update(UpdateRequest item); }")]
    [InlineData("API-03",
        "class ItemsController { ItemDto Put(ItemDto x) => x; }",
        "class ItemsController { ItemDto Put(ItemRequest x) => x; }")]
    [InlineData("API-05",
        "class ItemsController { ActionResult<Item> Get() => GetItem(); }",
        "class ItemsController { Item Get() => GetItem(); }")]
    [InlineData("NAM-08",
        "class C { public int BookingID {get;set;} }",
        "class C { public int BookingId {get;set;} }")]
    [InlineData("KF-12",
        "class AccountModel { public int Amount {get;set;} }",
        "class AccountModel { public int Amount {get;init;} }")]
    [InlineData("DB-01",
        "class ItemEntity { int Count => Items.Count; }",
        "class ItemEntity { int Count {get;} }")]
    [InlineData("DOM-04",
        "class PriceValueObject { public int Amount {get;set;} }",
        "class PriceValueObject { public int Amount {get;init;} }")]
    [InlineData("DOM-05",
        "class ItemModel { public int ItemId {get;} }",
        "class ItemModel { public ItemId ItemId {get;} }")]
    [InlineData("TYP-02",
        "class C { [Required] public string Value {get;init;} }",
        "class C { [Required] public required string Value {get;init;} }")]
    [InlineData("TYP-05",
        "class ItemRequest { ItemEntity Item {get;} }",
        "class ItemRequest { ItemDto Item {get;} }")]
    [InlineData("BLZ-07",
        "class PageViewModel { public static int Count {get;set;} }",
        "class PageViewModel { public int Count {get;set;} }")]
    [InlineData("TYP-03",
        "class C { void Run() { var id = default(ItemId); } }",
        "class C { void Run() { var id = new ItemId(1); } }")]
    [InlineData("NAM-03",
        "class C { void Run() { var ctx = Get(); } }",
        "class C { void Run() { var context = Get(); } }")]
    [InlineData("NAM-07",
        "class C { private int count; }",
        "class C { private int _count; }")]
    [InlineData("DI-02",
        "interface IItemReadRepository {}",
        "interface IItemRepository {}")]
    [InlineData("CS-07",
        "class C { public class Child {} }",
        "class C { private class Child {} }")]
    [InlineData("DI-01",
        "class ItemService {  }",
        "class ItemService : IItemService {  }")]
    [InlineData("DI-07",
        "public class ItemService : IItemService {}",
        "internal class ItemService : IItemService {}")]
    [InlineData("DRY-07",
        "class Item : ItemBase {}",
        "class Item : IItem {}")]
    [InlineData("DRY-04",
        "class ItemBase { void M() => inner.M(); }",
        "class ItemBase { void M() => 42; }")]
    [InlineData("UI-06",
        "class C { [Parameter] public bool A {get;set;} [Parameter] public bool B {get;set;} }",
        "class C { [Parameter] public bool A {get;set;} [Parameter] public string B {get;set;} }")]
    [InlineData("BLZ-09",
        "class PageViewModel { bool IsLoading {get;} bool IsLoaded {get;} }",
        "class PageViewModel { bool IsLoading {get;} string Message {get;} }")]
    [InlineData("TEST-04",
        "class C { [Fact] public void Run() { mock.VerifyAll(); } }",
        "class C { void Run() { mock.VerifyAll(); } }")]
    [InlineData("TEST-05",
        "class C { [Fact] public void Run() { type.GetMethod(name); } }",
        "class C { void Run() { type.GetMethod(name); } }")]
    [InlineData("TEST-12",
        "class C { [Fact] public void Run() { var sut = new C(); } }",
        "class C { void Run() { var sut = new C(); } }")]
    [InlineData("TEST-17",
        "class C { [Fact] public void Run() { Run(MockBehavior.Strict); } }",
        "class C { void Run() { Run(MockBehavior.Strict); } }")]
    [InlineData("TEST-19",
        "class C { [Fact] public void Run() { var id = Guid.NewGuid(); } }",
        "class C { void Run() { var id = Guid.NewGuid(); } }")]
    [InlineData("TEST-20",
        "class C { [Fact] public void Run() { Run(true,false,true); } }",
        "class C { void Run() { Run(true,false,true); } }")]
    [InlineData("TEST-21",
        "class C { [Fact] public void Run() { var now = DateTime.Now; } }",
        "class C { void Run() { var now = DateTime.Now; } }")]
    [InlineData("TEST-22",
        "class C { [Fact] public void Run() { Assert.Throws<Exception>(Run); } }",
        "class C { void Run() { Assert.Throws<Exception>(Run); } }")]
    [InlineData("TEST-23",
        "class C { [Fact] public void Run() { options.UseInMemoryDatabase(name); } }",
        "class C { void Run() { options.UseInMemoryDatabase(name); } }")]
    [InlineData("TEST-24",
        "class C { [Fact] public void Run() { db.EnsureCreated(); } }",
        "class C { void Run() { db.EnsureCreated(); } }")]
    [InlineData("TEST-25",
        "class C { [Fact] public void Run() { tx.Rollback(); } }",
        "class C { void Run() { tx.Rollback(); } }")]
    [InlineData("TEST-27",
        "class C { [Fact] public void Run() { db.SaveChanges(); db.Find(id); } }",
        "class C { void Run() { db.SaveChanges(); db.Find(id); } }")]
    [InlineData("TEST-30",
        "class C { [Fact] public void Run() { var c = new ItemController(); } }",
        "class C { void Run() { var c = new ItemController(); } }")]
    [InlineData("TEST-31",
        "class C { [Fact] public void Run() { host.ConfigureTestServices(Setup); } }",
        "class C { void Run() { host.ConfigureTestServices(Setup); } }")]
    [InlineData("TEST-32",
        "class C { [Fact] public void Run() { client.GetFromJsonAsync<ItemDto>(url); } }",
        "class C { void Run() { client.GetFromJsonAsync<ItemDto>(url); } }")]
    [InlineData("TEST-34",
        "class C { [Fact] public void Run() { JsonSerializer.Serialize(new ItemDto()); } }",
        "class C { void Run() { JsonSerializer.Serialize(new ItemDto()); } }")]
    [InlineData("TEST-38",
        "class C { [Fact] public void Run() { cut.MarkupMatches(html); } }",
        "class C { void Run() { cut.MarkupMatches(html); } }")]
    [InlineData("TEST-39",
        "class C { [Fact] public void Run() { page.Locator(\"div\"); } }",
        "class C { void Run() { page.Locator(\"div\"); } }")]
    [InlineData("TEST-08",
        "class C { [TestMethod] public void Read() {} }",
        "class C { [Fact] public void Run() {  } }")]
    [InlineData("TEST-10",
        "class C { [Fact] public void Run() {  } }",
        "class C { [Fact] public void M_When_Then() {} }")]
    [InlineData("TEST-13",
        "partial class C { [Fact] void M() {} }",
        "class C { [Fact] public void Run() {  } }")]
    [InlineData("TEST-14",
        "class C : TestBase { [Fact] void M() {} }",
        "class C { [Fact] public void Run() {  } }")]
    [InlineData("EF-01",
        "class C { void Run() { var db = factory.CreateDbContext(); } }",
        "class C { void Run() { using var db = factory.CreateDbContext(); } }")]
    [InlineData("EF-02",
        "class C { void Run() { db.Items.ToListAsync(); } }",
        "class C { void Run() { db.Items.AsNoTracking().ToListAsync(); } }")]
    [InlineData("EF-04",
        "class C { void Run() { db.Items.ToList().Select(x => x.Id); } }",
        "class C { void Run() { db.Items.Select(x => x.Id); } }")]
    [InlineData("EF-05",
        "class C { void Run() { db.Items.Where(x => key == null || x.Key == key); } }",
        "class C { void Run() { db.Items.Where(x => x.Key == key); } }")]
    [InlineData("EF-06",
        "class C { void Run() { db.Items.FirstOrDefaultAsync(); } }",
        "class C { void Run() { db.Items.OrderBy(x => x.Id).FirstOrDefaultAsync(); } }")]
    [InlineData("EF-07",
        "class C { void Run() { db.Update(db.Find(id)); } }",
        "class C { void Run() { db.Update(entity); } }")]
    [InlineData("EF-09",
        "class C { void OnModelCreating() { builder.Entity<Item>(); } }",
        "class C { void Configure() { builder.Entity<Item>(); } }")]
    [InlineData("EF-10",
        "class C { void Run() { db.FromSqlRaw(sql); } }",
        "class C { void Run() { db.Where(x => x.Active); } }")]
    [InlineData("DI-05",
        "class Startup { void Run() { services.AddScoped<IService, Service>(); } }",
        "class BusinessModule { void Run() { services.AddScoped<IService, Service>(); } }")]
    [InlineData("MÖN-03",
        "class C { void Run() { mediator.Send(request); } }",
        "class C { void Run() { service.Send(request); } }")]
    [InlineData("API-09",
        "class C { void Run() { response.EnsureSuccessStatusCode(); } }",
        "class C { void Run() { response.ReadProblemAsync(); } }")]
    [InlineData("FORM-08",
        "class C { void Run() { editContext.IsModified(); } }",
        "class C { void Run() { editContext.Validate(); } }")]
    [InlineData("FORM-04",
        "class C { void Run() { services.AddFluentValidation(); } }",
        "class C { void Run() { services.AddServices(); } }")]
    [InlineData("BLZ-08",
        "class C { void Run() { services.AddScoped<PageViewModel>(); } }",
        "class C { void Run() { services.AddScoped<PageService>(); } }")]
    [InlineData("API-06",
        "class C { void Run() { problem.Detail.Contains(text); } }",
        "class C { void Run() { problem.Title.Contains(text); } }")]
    [InlineData("API-07",
        "class C { void Run() { var client = new HttpClient(); } }",
        "class C { void Run() { var client = factory.CreateClient(); } }")]
    [InlineData("API-11",
        "class ItemClient { ItemModel Get() => new ItemModel(); }",
        "class ItemClient { ItemDto Get() => new ItemDto(); }")]
    [InlineData("API-01",
        "class ItemController(IItemRepository items) {}",
        "class ItemController(IItemService items) {}")]
    [InlineData("ARK-04",
        "class ItemService(IOtherService other) {}",
        "class ItemService(IOtherRepository other) {}")]
    [InlineData("DI-04",
        "class ItemService(IItemRepository items) {}",
        "class ItemService(IClock items) {}")]
    [InlineData("EF-03",
        "class ItemEntity { Item ToModel() => new Item(); }",
        "class ItemMapper { Item ToModel() => new Item(); }")]
    [InlineData("BLZ-10",
        "class C { Task OnInitializedAsync() => LoadAsync(); }",
        "class C { Task OnParametersSetAsync() => LoadAsync(); }")]
    [InlineData("BLZ-11",
        "class C { async Task OnParametersSetAsync() { await Load(); value = result; } }",
        "class C { async Task OnParametersSetAsync() { value = result; await Load(); } }")]
    [InlineData("BLZ-05",
        "class C { void OnSelected() { service.Save(); } }",
        "class C { void OnSelected() { service.Select(); } }")]
    [InlineData("FORM-02",
        "class C { void OnParametersSet() { form = new EditFormModel(); } }",
        "class C { void OnInitialized() { form = new EditFormModel(); } }")]
    [InlineData("FORM-10",
        "class C { async Task HandleValidSubmit() { await Save(); } }",
        "class C { async Task HandleValidSubmit() { try { await Save(); } finally { saving=false; } } }")]
    [InlineData("API-10",
        "class C { void M() { switch(problem.Type) {case \"bad\":break;} } }",
        "class C { void M() { switch(problem.Type) {case \"bad\":break; default: break;} } }")]
    [InlineData("FORM-01",
        "class EditFormModel { public int Id {get;init;} }",
        "class EditFormModel { public int Id {get;set;} }")]
    [InlineData("ARK-03",
        "public class ItemRepository {}",
        "internal class ItemRepository {}")]
    [InlineData("DRY-03",
        "class AResult { int Id {get;} } class BResult { int Id {get;} }",
        "class AResult { int Id {get;} } class BResult { int Count {get;} }")]
    [InlineData("FEL-06",
        "class BusinessException : Exception {}",
        "abstract class BusinessException : Exception {}")]
    public async Task Analyze_SpecificPattern_ReportsOnlyTheCandidate(string rule, string example, string other)
    {
        var id = Assert.Single(RuleCatalog.Current.GetRule(rule).Checks).Id;

        Assert.Contains(Analyze(example), o => o.Id == id && o.Start >= 0 && o.Start + o.Length <= example.Length);
        Assert.DoesNotContain(Analyze(other), o => o.Id == id);
        var positive = await AnalyzerTests.AnalyzeAsync(example, requireCleanCompilation: false);
        var negative = await AnalyzerTests.AnalyzeAsync(other, requireCleanCompilation: false);

        Assert.Contains(positive, diagnostic => diagnostic.Id == id && diagnostic.Location.IsInSource);
        Assert.DoesNotContain(negative, diagnostic => diagnostic.Id == id);
    }

    private static IReadOnlyList<Observation> Analyze(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source);
        var root = tree.GetCompilationUnitRoot();
        Assert.False(root.ContainsDiagnostics, source);

        return ReviewChecks.Analyze(root, CancellationToken.None);
    }
}
