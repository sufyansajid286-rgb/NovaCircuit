# NovaCircuit Database Design

## Database Overview

NovaCircuit uses Microsoft SQL Server with Entity Framework Core Code-First.
The database is named `NovaCircuitDb`.

The system stores customers, profiles, addresses, categories, products,
carts, wishlist items, orders, order items, payments, reviews, and
notifications.

## Main Tables

| Table | Purpose |
|---|---|
| AspNetUsers | Stores admin and customer accounts |
| AspNetRoles | Stores Admin and Customer roles |
| AspNetUserRoles | Connects users with roles |
| CustomerProfiles | Stores extra customer profile information |
| Addresses | Stores saved delivery addresses |
| Categories | Stores electronics categories |
| Products | Stores product information, price, stock, and image |
| Carts | Stores one active cart for each customer |
| CartItems | Stores products added to a cart |
| WishlistItems | Stores products saved by customers |
| Orders | Stores customer order and delivery information |
| OrderItems | Stores products included in each order |
| Payments | Stores Cash on Delivery payment status |
| Reviews | Stores customer ratings and comments |
| Notifications | Stores admin and customer in-app notifications |

## Relationships

- One user can have one customer profile.
- One user can save multiple delivery addresses.
- One user can have one active cart.
- One cart can contain multiple cart items.
- One category can contain multiple products.
- One user can save multiple wishlist items.
- One user can place multiple orders.
- One order can contain multiple order items.
- One order has one payment record.
- One product can receive multiple reviews.
- One user can write one review for a purchased product.
- One user can receive multiple notifications.

## Primary Keys and Foreign Keys

- Every main table has an `Id` primary key, except Identity user tables,
  which use a string `Id`.
- `Products.CategoryId` is a foreign key to `Categories.Id`.
- `CartItems.CartId` is a foreign key to `Carts.Id`.
- `CartItems.ProductId` is a foreign key to `Products.Id`.
- `Orders.UserId` is a foreign key to `AspNetUsers.Id`.
- `OrderItems.OrderId` is a foreign key to `Orders.Id`.
- `OrderItems.ProductId` is a foreign key to `Products.Id`.
- `Payments.OrderId` is a foreign key to `Orders.Id`.
- `Reviews.ProductId` is a foreign key to `Products.Id`.
- `Reviews.UserId` is a foreign key to `AspNetUsers.Id`.
- `Notifications.UserId` is a foreign key to `AspNetUsers.Id`.

## Unique Constraints

- Category slug must be unique.
- Product SKU must be unique.
- Product slug must be unique.
- One user can have only one customer profile.
- One user can have only one active cart.
- The same product cannot be duplicated in one cart.
- The same product cannot be duplicated in one wishlist.
- One user can review the same product only once.
- Order number must be unique.
- One order can have only one payment record.

## Data Integrity Rules

- Product price must be greater than zero.
- Discount price must be lower than the regular price.
- Product stock cannot be negative.
- Cart quantity must be at least one.
- Customers cannot order more than the available stock.
- Stock decreases after an order is placed.
- Stock is restored when an order is cancelled.
- Reviews are allowed only after order delivery.
- Reviews require admin approval before public display.
- Cash on Delivery payment becomes Paid when the order is delivered.
- Admins receive a notification when a customer places an order.
- Customers receive a notification when their order status changes.
- Notifications can be marked as read individually or all at once.

## Normalization

The database follows normalized design principles:

- Customer information is stored in user and profile tables.
- Product information is stored once in the Products table.
- Category names are not repeated inside every product row.
- Cart items reference products instead of copying full product data.
- Order items store product name, SKU, image, and unit price snapshots
  so old orders remain correct even if product details change later.
- Payment information is stored separately from order information.
- Notification information is stored separately and linked to the
  receiving user.