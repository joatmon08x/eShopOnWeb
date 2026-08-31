@sequential @storefront @ci
Feature: My orders
  As an anonymous visitor
  I must authenticate before viewing order history

  Scenario: Anonymous my-orders redirects to login
    Given the storefront is available
    When I request my orders without following redirects
    Then I should be redirected to the account login
