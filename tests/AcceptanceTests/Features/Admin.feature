@sequential @admin
Feature: Admin Blazor catalog
  The Blazor WASM admin UI at /admin is untested by existing FunctionalTests.
  Browser automation against WASM is brittle in CI; the Public API admin path
  is covered in PublicApi.feature. The UI scenario below is best-effort.

  # Ignored: requires Playwright + both Web and PublicApi processes with a real
  # browser; WebApplicationFactory TestServer cannot host Blazor WASM reliably.
  @ignore @browser
  Scenario: Admin opens /admin and sees the catalog list
    Given Web and PublicApi are running for admin UI
    When I open "/admin" as "admin@microsoft.com"
    Then I should see the admin catalog list

  @ci @publicapi
  Scenario: Admin API token can list catalog for admin UI backend
    Given the public API is available
    When I POST authenticate with username "admin@microsoft.com" and password "Pass@word1"
    And I GET catalog items with page size 10 using the API token
    Then the catalog response should include at least 1 item
