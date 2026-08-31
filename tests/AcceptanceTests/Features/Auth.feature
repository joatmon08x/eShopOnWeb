@sequential @storefront @ci
Feature: Storefront authentication
  As a shopper
  I want to sign in with seeded demo credentials
  So that I can checkout and manage my account

  Scenario: Demo user can sign in
    Given the storefront is available
    When I sign in as "demouser@microsoft.com" with password "Pass@word1" without following redirects
    Then I should be signed in successfully

  Scenario: Bad password fails to sign in
    Given the storefront is available
    When I sign in as "demouser@microsoft.com" with password "badpassword" without following redirects
    Then the sign-in should be rejected
