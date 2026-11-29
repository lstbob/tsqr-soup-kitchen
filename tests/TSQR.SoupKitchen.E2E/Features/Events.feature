@e2e
Feature: Soup kitchen events
  A coordinator plans meal events. Members of the community see them.

  @api @REQ-1
  Scenario: A signed-in user lists the meal events
    Given I am signed in as the admin
    And an event named "Winter soup night" exists
    When I send a GET request to "/api/soup-kitchen/events?pageSize=100"
    Then the response status is 200
    And the response JSON has "items"
    And the response JSON has "totalCount"
    And the event list contains the event

  @api @REQ-2
  Scenario: A coordinator creates an event
    Given I am signed in as the admin
    When I create an event named "Harvest dinner" for 2 days from now with room for 40 guests
    Then the response status is 200
    And the response JSON has "id"
    When I open the created event
    Then the response status is 200
    And the response JSON "name" is "Harvest dinner"
    And the response JSON "statusName" is "Planned"
    And the response JSON "maxGuests" is "40"

  @api @REQ-5
  Scenario: An event with a date in the past is rejected
    Given I am signed in as the admin
    When I create an event named "Yesterday's lunch" dated 3 days ago
    Then the response status is 400
    And the response JSON "code" is "CreateFailed"

  @api @REQ-7
  Scenario: A request without an access token is rejected
    Given I am not signed in
    When I send a GET request to "/api/soup-kitchen/events"
    Then the response status is 401
