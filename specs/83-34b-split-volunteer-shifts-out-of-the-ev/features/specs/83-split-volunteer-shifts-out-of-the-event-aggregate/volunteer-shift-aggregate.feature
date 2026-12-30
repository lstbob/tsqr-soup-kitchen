Feature: Volunteer shifts are their own aggregate
  The kitchen signs up members as volunteers for an event. A volunteer shift is its own
  aggregate, so a sign-up, confirmation or cancellation never touches the event and never
  causes a conflict on it. A member has at most one active shift per event.

  @unit @REQ-1 @REQ-2
  Scenario: A volunteer shift is an aggregate root and the event does not hold volunteers
    Given the soup kitchen domain model
    When I inspect the volunteer shift and the event types
    Then a volunteer shift is an aggregate root that holds the id of its event
    And the event has no member that refers to a volunteer or a volunteer shift

  @unit @REQ-3
  Scenario: Signing up a volunteer keeps the row version of the event
    Given an event of community A with a known row version
    When a manager of community A signs up member 42 as a cook for the event
    Then the volunteer shift is stored
    And the row version of the event is unchanged

  @unit @REQ-4
  Scenario: Confirming and cancelling a volunteer shift keeps the row version of the event
    Given an event of community A with a pending volunteer shift of member 42
    And the row version of the event is known
    When a manager of community A confirms the shift and then cancels it
    Then the shift is cancelled
    And the row version of the event is unchanged

  @unit @REQ-5
  Scenario: A second active sign-up of the same member is rejected
    Given an event of community A with a pending volunteer shift of member 42
    When a manager of community A signs up member 42 as a server for the event
    Then the sign-up is rejected with the validation error "Member is already signed up for this event."
    And the event still has one active shift of member 42
    And nothing is saved

  @unit @REQ-6
  Scenario: Two parallel sign-ups of the same member store one shift
    Given an event of community A
    When two managers sign up member 42 for the event at the same time
    Then one sign-up is answered with 200
    And the other sign-up is answered with 400 and the message "Member is already signed up for this event."
    And the event has exactly one active shift of member 42

  @unit @REQ-6
  Scenario: A sign-up that loses the race at the database is a validation error
    Given an event of community A with no active shift of member 42
    And the database already holds an active shift of member 42 that a parallel request stored
    When a manager of community A signs up member 42 for the event
    Then the sign-up is rejected with the validation error "Member is already signed up for this event."
    And nothing is saved
    And no domain event is dispatched

  @unit @REQ-7
  Scenario: A member can sign up again after a cancellation
    Given an event of community A with a cancelled volunteer shift of member 42
    When a manager of community A signs up member 42 as a cook for the event
    Then the volunteer shift is stored
    And the event has one cancelled and one pending shift of member 42

  @unit @REQ-9
  Scenario: A transition at an event of another community is not found
    Given an event of community B with a volunteer shift
    When a manager of community A confirms the shift at that event
    Then the answer is a not found error with the code EventNotFound
    And nothing is saved

  @unit @REQ-10
  Scenario: A shift of another community or another event is not found
    Given an event of community A
    And a volunteer shift that belongs to another community or another event
    When a manager of community A confirms that shift at the event
    Then the answer is a not found error with the code VolunteerNotFound
    And nothing is saved

  @unit @REQ-11
  Scenario: A stale volunteer shift update is a conflict
    Given a volunteer shift whose row version changed after it was loaded
    When the shift is saved
    Then the save fails with a concurrency conflict for the entity Volunteers

  @unit @REQ-12
  Scenario: Signing up a volunteer raises the volunteer signed up event
    Given an event of community A
    When a manager of community A signs up member 42 as a cook for the event
    Then a volunteer signed up event is dispatched after the commit with the event, member 42, the role cook and community A

  @unit @REQ-13
  Scenario: Deleting an event soft-deletes its volunteer shifts
    Given an event with volunteer shifts
    When the event is deleted
    Then the volunteer shifts of the event are soft-deleted

  @unit @REQ-14
  Scenario: The event still guards its guest capacity
    Given an event with room for 4 guests and 3 registered guests
    When a guest registers for 2 people
    Then the registration is rejected because the capacity would be exceeded

  @unit @REQ-15
  Scenario: Confirming a cancelled shift is a validation error
    Given an event of community A with a cancelled volunteer shift
    When a manager of community A confirms the shift
    Then the answer is a validation error for the volunteer status
    And the shift is still cancelled
    And nothing is saved
