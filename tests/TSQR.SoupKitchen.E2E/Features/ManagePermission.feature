@e2e
Feature: Soup kitchen management permission
  Soup-kitchen managers change soup-kitchen data and see the guest list.

  @api @REQ-5
  Scenario: A manager creates an event
    Given I am signed in as the admin
    When I create an event named "Managed dinner" for 2 days from now with room for 20 guests
    Then the response status is 200
    And the response JSON has "id"

  @api @REQ-5
  Scenario: A manager registers and lists the guests of an event
    Given I am signed in as the admin
    And an event named "Managed guest night" with room for 10 guests exists
    When I register the guest "Mira Koleva" for 1 people at the event
    Then the response status is 200
    When I list the guests of the event
    Then the response status is 200
    And the response JSON "totalCount" is "1"
    And the response JSON "items.0.name" is "Mira Koleva"

  @api @REQ-5
  Scenario: A manager registers a volunteer for an event
    Given I am signed in as the admin
    And an event named "Volunteer evening" with room for 10 guests exists
    When I register member 42 as a volunteer cook at the event
    Then the response status is 200
    And the response JSON has "id"
