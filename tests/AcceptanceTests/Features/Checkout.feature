@sequential @storefront @ci
Feature: Checkout
  As a demo shopper
  I want to add an item, sign in, and pay
  So that I receive an order confirmation

  Scenario: Add item, login, and complete checkout
    Given the storefront is available
    When I open the home page
    And I add catalog item 2 named "shirt" priced "8.50" to the basket
    And I sign in as "demouser@microsoft.com" with password "Pass@word1" returning to checkout
    And I pay for the basket with quantity 1
    Then I should see the order success page
    And I should see "Thanks for your Order!"
