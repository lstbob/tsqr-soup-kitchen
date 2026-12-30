@e2e
Feature: Volunteer shifts are their own aggregate
  The kitchen signs up members as volunteers for an event. A volunteer shift is its own
  aggregate, so a sign-up, confirmation or cancellation never touches the event and never
  causes a conflict on it. A member has at most one active shift per event.

  @api @REQ-16
  Scenario: A coordinator signs up a volunteer for an event
    Given I am signed in as the admin
    And an event named "Volunteer shift night" exists
    When I register member 42 as a volunteer cook at the event
    Then the response status is 200
    And the response JSON has "id"
    When I list the volunteers of the event
    Then the response status is 200
    And the response JSON "totalCount" is "1"
    And the response JSON "items.0.memberId" is "42"
    And the response JSON "items.0.statusName" is "Pending"

  @api @REQ-5
  Scenario: A second sign-up of the same member is rejected
    Given I am signed in as the admin
    And an event named "Duplicate volunteer night" exists
    And member 42 is signed up as a volunteer cook at the event
    When I register member 42 as a volunteer cook at the event
    Then the response status is 400
    And the response JSON "message" is "Member is already signed up for this event."
    When I list the volunteers of the event
    Then the response JSON "totalCount" is "1"

  @api @REQ-7 @REQ-4
  Scenario: A member signs up again after a cancellation
    Given I am signed in as the admin
    And an event named "Second chance night" exists
    And member 42 is signed up as a volunteer cook at the event
    When I cancel the volunteer sign-up
    Then the response status is 200
    When I register member 42 as a volunteer cook at the event
    Then the response status is 200
    When I list the volunteers of the event
    Then the response JSON "totalCount" is "2"
    And the response JSON "items.0.statusName" is "Cancelled"
    And the response JSON "items.1.statusName" is "Pending"

  @api @REQ-4
  Scenario: A coordinator confirms a volunteer sign-up
    Given I am signed in as the admin
    And an event named "Confirmation night" exists
    And member 42 is signed up as a volunteer cook at the event
    When I confirm the volunteer sign-up
    Then the response status is 200
    When I list the volunteers of the event
    Then the response JSON "items.0.statusName" is "Confirmed"

  @api @REQ-15
  Scenario: Confirming a cancelled sign-up is rejected
    Given I am signed in as the admin
    And an event named "Cancelled confirmation night" exists
    And member 42 is signed up as a volunteer cook at the event
    And I cancel the volunteer sign-up
    When I confirm the volunteer sign-up
    Then the response status is 400
    And the response JSON "code" is "TransitionFailed"
    When I list the volunteers of the event
    Then the response JSON "items.0.statusName" is "Cancelled"

  @api @REQ-10
  Scenario: Confirming a sign-up that does not exist is not found
    Given I am signed in as the admin
    And an event named "Missing volunteer night" exists
    When I confirm a volunteer sign-up that does not exist at the event
    Then the response status is 404
    And the response JSON "code" is "VolunteerNotFound"

  @api @REQ-9
  Scenario: Cancelling a sign-up at an event that does not exist is not found
    Given I am signed in as the admin
    And an event named "Real volunteer night" exists
    And member 42 is signed up as a volunteer cook at the event
    When I cancel the volunteer sign-up at an event that does not exist
    Then the response status is 404
    And the response JSON "code" is "EventNotFound"

  @api @REQ-8
  Scenario: A sign-up for an event that does not exist is rejected
    Given I am signed in as the admin
    When I register member 42 as a volunteer cook at an event that does not exist
    Then the response status is 400
    And the response JSON "code" is "CreateFailed"
