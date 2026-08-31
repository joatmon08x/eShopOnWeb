@sequential @publicapi @ci
Feature: Public API characterization
  As an API client
  I want authenticate and catalog endpoints to keep today's behavior
  So the strangler vine detects regressions during dependency upgrades

  Scenario: Authenticate succeeds for demo user
    Given the public API is available
    When I POST authenticate with username "demouser@microsoft.com" and password "Pass@word1"
    Then the authenticate result should be true
    And I should receive an API token

  Scenario: Authenticate fails for bad password
    Given the public API is available
    When I POST authenticate with username "demouser@microsoft.com" and password "badpassword"
    Then the authenticate result should be false

  Scenario: List catalog items
    Given the public API is available
    When I GET catalog items with page size 10
    Then the catalog response should include at least 1 item
    And the catalog response should include an item named ".NET Bot Black Sweatshirt"

  Scenario: Get seeded catalog item by id
    Given the public API is available
    When I GET catalog item 5
    Then the catalog item name should be "Roslyn Red Sheet"

  Scenario: Demo user cannot create catalog items
    Given the public API is available
    When I POST authenticate with username "demouser@microsoft.com" and password "Pass@word1"
    And I create a catalog item named "bdd demouser item" as the authenticated API user
    Then the API response status should be 403

  Scenario: Admin can create catalog items
    Given the public API is available
    When I POST authenticate with username "admin@microsoft.com" and password "Pass@word1"
    And I create a catalog item named "bdd admin item" as the authenticated API user
    Then the API response should succeed
    And the created catalog item name should be "bdd admin item"
