@e2e
Feature: Soup kitchen guests
  Guests register for an event. The event capacity limits the registrations.

  @api @REQ-3
  Scenario: A user registers a guest for an event
    Given I am signed in as the admin
    And an event named "Guest night" with room for 10 guests exists
    When I register the guest "Ana Petrova" for 2 people at the event
    Then the response status is 200
    And the response JSON has "id"
    When I list the guests of the event
    Then the response status is 200
    And the response JSON "totalCount" is "1"
    And the response JSON "items.0.name" is "Ana Petrova"
    And the response JSON "items.0.guestCount" is "2"

  @api @REQ-6
  Scenario: A guest registration above the event capacity is rejected
    Given I am signed in as the admin
    And an event named "Small table" with room for 2 guests exists
    When I register the guest "Boris Ivanov" for 3 people at the event
    Then the response status is 400
    And the response JSON "code" is "CreateFailed"
