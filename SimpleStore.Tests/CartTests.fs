module CartTests

open Xunit
open FsUnit.Xunit
open SimpleStore

[<Fact>]
let ``empty cart returns empty list`` () =
    let cart = CartModule.empty 1
    cart.Items |> should be Empty

[<Fact>]
let ``empty cart has correct user id`` () =
    let cart = CartModule.empty 42
    cart.UserId |> should equal 42

[<Fact>]
let ``addItem adds product to cart`` () =
    let cart = CartModule.empty 1
    let newCart = CartModule.addItem cart 101 1
    newCart.Items |> List.length |> should equal 1

[<Fact>]
let ``addItem with quantity adds correct quantity`` () =
    let cart = CartModule.empty 1
    let newCart = CartModule.addItem cart 101 3
    let item = newCart.Items |> List.head
    item.Quantity |> should equal 3

[<Fact>]
let ``addItem same product increases quantity`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 2
    let cart3 = CartModule.addItem cart2 101 3
    
    cart3.Items |> List.length |> should equal 1
    let item = cart3.Items |> List.head
    item.Quantity |> should equal 5

[<Fact>]
let ``addItem different products creates separate items`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 1
    let cart3 = CartModule.addItem cart2 102 1
    
    cart3.Items |> List.length |> should equal 2

[<Fact>]
let ``removeItem removes product from cart`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 1
    let cart3 = CartModule.removeItem cart2 101
    
    cart3.Items |> should be Empty

[<Fact>]
let ``removeItem does not affect other items`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 1
    let cart3 = CartModule.addItem cart2 102 1
    let cart4 = CartModule.removeItem cart3 101
    
    cart4.Items |> List.length |> should equal 1
    cart4.Items |> List.head |> fun i -> i.ProductId |> should equal 102

[<Fact>]
let ``updateQuantity changes item quantity`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 1
    let cart3 = CartModule.updateQuantity cart2 101 5
    
    let item = cart3.Items |> List.head
    item.Quantity |> should equal 5

[<Fact>]
let ``updateQuantity to zero removes item`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 1
    let cart3 = CartModule.updateQuantity cart2 101 0
    
    cart3.Items |> should be Empty

[<Fact>]
let ``clear removes all items`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 2
    let cart3 = CartModule.addItem cart2 102 3
    let cart4 = CartModule.clear cart3
    
    cart4.Items |> should be Empty
    cart4.UserId |> should equal 1

[<Fact>]
let ``itemCount returns total quantity`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 2
    let cart3 = CartModule.addItem cart2 102 3
    
    CartModule.itemCount cart3 |> should equal 5

[<Fact>]
let ``isEmpty returns true for empty cart`` () =
    let cart = CartModule.empty 1
    CartModule.isEmpty cart |> should be True

[<Fact>]
let ``isEmpty returns false for non-empty cart`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 1
    CartModule.isEmpty cart2 |> should be False

[<Fact>]
let ``contains returns true for existing product`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 1
    CartModule.contains cart2 101 |> should be True

[<Fact>]
let ``contains returns false for non-existing product`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 1
    CartModule.contains cart2 999 |> should be False

[<Fact>]
let ``getQuantity returns correct quantity`` () =
    let cart = CartModule.empty 1
    let cart2 = CartModule.addItem cart 101 5
    CartModule.getQuantity cart2 101 |> should equal 5

[<Fact>]
let ``getQuantity returns 0 for non-existing product`` () =
    let cart = CartModule.empty 1
    CartModule.getQuantity cart 101 |> should equal 0

[<Fact>]
let ``cart is immutable - original unchanged after addItem`` () =
    let original = CartModule.empty 1
    let _ = CartModule.addItem original 101 1
    original.Items |> should be Empty
