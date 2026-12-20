# NovaCircuit Entity Relationship Diagram

```mermaid
erDiagram
    APPLICATION_USER ||--o| CUSTOMER_PROFILE : has
    APPLICATION_USER ||--o{ ADDRESS : owns
    APPLICATION_USER ||--o| CART : has
    APPLICATION_USER ||--o{ WISHLIST_ITEM : saves
    APPLICATION_USER ||--o{ ORDER : places
    APPLICATION_USER ||--o{ REVIEW : writes
    APPLICATION_USER ||--o{ NOTIFICATION : receives

    CATEGORY ||--o{ PRODUCT : contains

    CART ||--o{ CART_ITEM : contains
    PRODUCT ||--o{ CART_ITEM : appears_in
    PRODUCT ||--o{ WISHLIST_ITEM : saved_as
    PRODUCT ||--o{ ORDER_ITEM : ordered_as
    PRODUCT ||--o{ REVIEW : receives

    ADDRESS ||--o{ ORDER : used_for
    ORDER ||--o{ ORDER_ITEM : contains
    ORDER ||--|| PAYMENT : has

    APPLICATION_USER {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
        string PasswordHash
        datetime CreatedAt
    }

    CUSTOMER_PROFILE {
        int Id PK
        string UserId FK
        string AlternatePhone
        datetime DateOfBirth
        string Gender
        string ProfileImageUrl
    }

    ADDRESS {
        int Id PK
        string UserId FK
        string FullName
        string Phone
        string AddressLine1
        string City
        string Province
        string PostalCode
        boolean IsDefault
    }

    CATEGORY {
        int Id PK
        string Name
        string Slug UK
        string Description
        string ImageUrl
        int DisplayOrder
        boolean IsActive
    }

    PRODUCT {
        int Id PK
        string Sku UK
        string Name
        string Slug UK
        string Brand
        decimal Price
        decimal DiscountPrice
        int StockQuantity
        string ImageUrl
        int CategoryId FK
        boolean IsActive
        boolean IsFeatured
    }

    CART {
        int Id PK
        string UserId FK
        datetime CreatedAt
        datetime UpdatedAt
    }

    CART_ITEM {
        int Id PK
        int CartId FK
        int ProductId FK
        int Quantity
        decimal UnitPrice
    }

    WISHLIST_ITEM {
        int Id PK
        string UserId FK
        int ProductId FK
        datetime AddedAt
    }

    ORDER {
        int Id PK
        string OrderNumber UK
        string UserId FK
        int AddressId FK
        string CustomerName
        string Phone
        string DeliveryAddress
        decimal Subtotal
        decimal DeliveryFee
        decimal TotalAmount
        string Status
        datetime PlacedAt
    }

    ORDER_ITEM {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductSku
        string ProductName
        decimal UnitPrice
        int Quantity
    }

    PAYMENT {
        int Id PK
        int OrderId FK
        string Method
        string Status
        decimal Amount
        datetime PaidAt
    }

    REVIEW {
        int Id PK
        int ProductId FK
        string UserId FK
        int Rating
        string Title
        string Comment
        boolean IsApproved
        datetime CreatedAt
    }

    NOTIFICATION {
        int Id PK
        string UserId FK
        string Type
        string Title
        string Message
        string LinkUrl
        boolean IsRead
        datetime CreatedAt
        datetime ReadAt
    }
```

## Relationship Summary

- One customer can have one profile.
- One customer can save multiple addresses.
- One customer can have one active cart.
- One cart can contain multiple items.
- One category can contain multiple products.
- One customer can place multiple orders.
- One order can contain multiple order items.
- One order has one payment.
- One product can receive multiple reviews.
- One user can receive multiple notifications.

