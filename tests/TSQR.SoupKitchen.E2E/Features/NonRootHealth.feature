@e2e
Feature: Soup kitchen health with the non-root image
  The image runs as a non-root user and still serves requests.

  @api @REQ-2
  Scenario: The health endpoint answers 200 for the non-root image
    Given I am signed in as the admin
    When I send a GET request to "/api/soup-kitchen/health"
    Then the response status is 200

  @api @REQ-3
  Scenario: A read request still works for the non-root image
    Given I am signed in as the admin
    When I send a GET request to "/api/soup-kitchen/events"
    Then the response status is not a server error
