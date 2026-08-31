@sequential @storefront @ci
Feature: Shopping basket
  As a visitor
  I want to add items and change quantities
  So that checkout reflects the current basket

  Scenario: Add a catalog item to the basket
    Given the storefront is available
    When I open the home page
    And I add catalog item 2 named "shirt" to the basket
    Then the basket should contain ".NET Black & White Mug"

  Scenario: Update basket quantity and see line total
    Given the storefront is available
    When I open the home page
    And I add catalog item 2 named "shirt" to the basket
    And I update the first basket line quantity to 49
    Then the basket page total should include "416.50"

  Scenario: Empty basket by setting quantity to zero
    Given the storefront is available
    When I open the home page
    And I add catalog item 2 named "shirt" to the basket
    And I update the first basket line quantity to 0
    Then I should see "Basket is empty"

  Scenario: Anonymous checkout redirects to login
    Given the storefront is available
    When I open the home page
    And I add catalog item 2 named "shirt" priced "8.50" to the basket
    And I attempt to checkout without signing in
    Then I should be on the identity login page
