namespace SimpleStore

open System

/// User roles in the system
type Role = 
    | Admin 
    | Customer

/// Product categories
type Category = 
    | Electronics 
    | Clothing 
    | Food 
    | Books 
    | Other

/// User account
type User = {
    Id: int
    Username: string
    PasswordHash: string
    Role: Role
}

/// Product in the catalog
type Product = {
    Id: int
    Name: string
    Description: string
    Price: decimal
    Category: Category
    Stock: int
    ImagePath: string option
}

/// Item in a shopping cart
type CartItem = {
    ProductId: int
    Quantity: int
}

/// Shopping cart (immutable)
type Cart = {
    UserId: int
    Items: CartItem list
}

/// Discount coupon
type Coupon = {
    Id: int
    Code: string
    DiscountPercent: decimal
    ExpiryDate: DateTime option
    IsActive: bool
}

/// Completed order
type Order = {
    Id: int
    UserId: int
    Items: CartItem list
    Total: decimal
    CouponCode: string option
    Timestamp: DateTime
}

/// Wishlist item
type WishlistItem = {
    UserId: int
    ProductId: int
}

/// Result type for operations
type OperationResult<'T> = 
    | Success of 'T
    | Failure of string

/// Helper module for Category
module Category =
    let toString = function
        | Electronics -> "Electronics"
        | Clothing -> "Clothing"
        | Food -> "Food"
        | Books -> "Books"
        | Other -> "Other"
    
    let fromString = function
        | "Electronics" -> Electronics
        | "Clothing" -> Clothing
        | "Food" -> Food
        | "Books" -> Books
        | _ -> Other

/// Helper module for Role
module Role =
    let toString = function
        | Admin -> "Admin"
        | Customer -> "Customer"
    
    let fromString = function
        | "Admin" -> Admin
        | _ -> Customer
