module PricingTests

open Xunit
open FsUnit.Xunit
open SimpleStore

// Helper to create a test catalog
let createTestCatalog () =
    [ { Id = 1; Name = "Laptop"; Description = ""; Price = 999.99m; Category = Electronics; Stock = 10; ImagePath = None }
      { Id = 2; Name = "T-Shirt"; Description = ""; Price = 29.99m; Category = Clothing; Stock = 50; ImagePath = None }
      { Id = 3; Name = "Book"; Description = ""; Price = 15.00m; Category = Books; Stock = 100; ImagePath = None } ]
    |> List.map (fun p -> p.Id, p)
    |> Map.ofList

[<Fact>]
let ``calculateSubtotal returns 0 for empty cart`` () =
    let catalog = createTestCatalog()
    let items: CartItem list = []
    
    Pricing.calculateSubtotal catalog items |> should equal 0m

[<Fact>]
let ``calculateSubtotal returns correct price for single item`` () =
    let catalog = createTestCatalog()
    let items = [ { ProductId = 1; Quantity = 1 } ]
    
    Pricing.calculateSubtotal catalog items |> should equal 999.99m

[<Fact>]
let ``calculateSubtotal multiplies by quantity`` () =
    let catalog = createTestCatalog()
    let items = [ { ProductId = 2; Quantity = 3 } ]
    
    Pricing.calculateSubtotal catalog items |> should equal 89.97m

[<Fact>]
let ``calculateSubtotal sums multiple items`` () =
    let catalog = createTestCatalog()
    let items = [ { ProductId = 1; Quantity = 1 }
                  { ProductId = 2; Quantity = 2 }
                  { ProductId = 3; Quantity = 1 } ]
    
    // 999.99 + (29.99 * 2) + 15.00 = 1074.97
    Pricing.calculateSubtotal catalog items |> should equal 1074.97m

[<Fact>]
let ``calculateSubtotal ignores non-existent products`` () =
    let catalog = createTestCatalog()
    let items = [ { ProductId = 999; Quantity = 1 } ]
    
    Pricing.calculateSubtotal catalog items |> should equal 0m

[<Fact>]
let ``applyDiscount with 10 percent`` () =
    let result = Pricing.applyDiscount 100m 10m
    result |> should equal 90m

[<Fact>]
let ``applyDiscount with 50 percent`` () =
    let result = Pricing.applyDiscount 200m 50m
    result |> should equal 100m

[<Fact>]
let ``applyDiscount with 0 percent returns same`` () =
    let result = Pricing.applyDiscount 100m 0m
    result |> should equal 100m

[<Fact>]
let ``applyDiscount with 100 percent returns 0`` () =
    let result = Pricing.applyDiscount 100m 100m
    result |> should equal 0m

[<Fact>]
let ``formatPrice formats correctly`` () =
    Pricing.formatPrice 99.99m |> should equal "$99.99"

[<Fact>]
let ``formatPrice rounds to 2 decimals`` () =
    Pricing.formatPrice 10.999m |> should equal "$11.00"

[<Fact>]
let ``formatPrice handles large numbers`` () =
    Pricing.formatPrice 1234.56m |> should equal "$1234.56"
