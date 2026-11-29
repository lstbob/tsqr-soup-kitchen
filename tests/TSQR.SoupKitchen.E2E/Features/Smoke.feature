@e2e
Feature: Soup kitchen health
  The gateway routes the health check to the soup kitchen service.

  @api @REQ-8
  Scenario: The soup kitchen service is healthy
    Given I am signed in as the admin
    When I send a GET request to "/api/soup-kitchen/health"
    Then the response status is 200
