@sequential @storefront @ci
Feature: Catalog storefront
  As a visitor
  I want to browse the seeded catalog
  So that I can see products available in today's eShopOnWeb monolith

  Scenario: Visitor sees seeded .NET catalog products
    Given the storefront is available
    When I open the home page
    Then I should see the product ".NET Bot Black Sweatshirt"
    And I should see the product ".NET Black & White Mug"
