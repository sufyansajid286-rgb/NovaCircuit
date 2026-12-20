# NovaCircuit Testing Report

## Testing Overview

NovaCircuit was tested through automated unit tests and manual
functional testing. The main customer, admin, order, notification,
Docker, and GitHub Actions workflows were verified.

## Automated Tests

The `NovaCircuit.Tests` project contains 10 xUnit tests. All tests
passed successfully.

| Test Area | Expected Result | Status |
|---|---|---|
| Discount selling price | Discount price is used when available | Passed |
| Regular selling price | Regular price is used without a discount | Passed |
| In-stock product | Product is marked in stock when quantity is above zero | Passed |
| Out-of-stock product | Product is marked out of stock when quantity is zero | Passed |
| Cart totals | Cart subtotal and total quantity are calculated correctly | Passed |
| Delivery fee | Rs. 350 is charged below the free-delivery limit | Passed |
| Free delivery | Delivery is free at Rs. 10,000 or above | Passed |
| Empty cart | Empty cart totals and delivery fee are zero | Passed |
| Checkout totals | Checkout subtotal, delivery fee, total, and quantity are correct | Passed |
| Order item total | Order item line total is calculated correctly | Passed |

## Manual Functional Tests

| ID | Test Case | Expected Result | Status |
|---|---|---|---|
| TC-01 | Guest opens home page | Hero, categories, and products are displayed | Passed |
| TC-02 | Guest searches and filters products | Matching products are displayed | Passed |
| TC-03 | Guest opens product details | Product information and 3D viewer are displayed | Passed |
| TC-04 | Guest clicks Add to Cart | User is redirected to login/register | Passed |
| TC-05 | Guest clicks Wishlist | User is redirected to login/register | Passed |
| TC-06 | Guest clicks Buy Now | User is redirected to login/register | Passed |
| TC-07 | Customer logs in | Customer account and profile are displayed | Passed |
| TC-08 | Customer adds product to cart | Product appears in the cart | Passed |
| TC-09 | Customer updates cart quantity | Cart totals update correctly | Passed |
| TC-10 | Customer adds product to wishlist | Product appears in the wishlist | Passed |
| TC-11 | Customer moves wishlist item to cart | Product moves from wishlist to cart | Passed |
| TC-12 | Customer places COD order | Order is placed with a unique order number | Passed |
| TC-13 | Customer views order details | Tracking, products, address, and payment summary are displayed | Passed |
| TC-14 | Customer receives order notification | Notification appears with unread count | Passed |
| TC-15 | Admin logs in | Admin panel is accessible | Passed |
| TC-16 | Admin receives new order notification | New order notification is displayed | Passed |
| TC-17 | Admin views dashboard | Customers, products, orders, and sales statistics are displayed | Passed |
| TC-18 | Admin edits product and image | Product information and image update successfully | Passed |
| TC-19 | Admin views categories | Categories and product counts are displayed | Passed |
| TC-20 | Admin confirms order | Order status changes to Confirmed | Passed |
| TC-21 | Customer receives status notification | Order status notification is displayed | Passed |
| TC-22 | Admin delivers order | Order status changes to Delivered | Passed |
| TC-23 | Customer submits product review | Review is saved for admin approval | Passed |
| TC-24 | Admin approves review | Review becomes visible on the product page | Passed |
| TC-25 | Customer uploads profile picture | Profile picture appears in profile and navbar | Passed |
| TC-26 | Customer adds delivery address | Address is saved and can be set as default | Passed |
| TC-27 | Customer cancels pending order | Order is cancelled and stock is restored | Passed |
| TC-28 | Cancellation notifications | Admin and customer receive cancellation notifications | Passed |
| TC-29 | Docker containers run | Web and SQL Server containers run successfully | Passed |
| TC-30 | Docker website opens | Website is accessible at http://localhost:8080 | Passed |
| TC-31 | GitHub Actions workflow runs | Build, tests, and Docker publish jobs pass | Passed |
| TC-32 | Mobile responsive view | Layout remains usable without overlapping content | Passed |

## Conclusion

All automated and manual test cases passed. NovaCircuit supports the
complete electronics e-commerce workflow, including guest browsing,
customer accounts, cart, wishlist, Buy Now, Cash on Delivery checkout,
order tracking, notifications, reviews, admin management, Docker, and
GitHub Actions CI/CD.