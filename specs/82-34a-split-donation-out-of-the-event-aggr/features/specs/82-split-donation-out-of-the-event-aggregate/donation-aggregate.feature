@e2e
Feature: Donations are their own aggregate
  The kitchen records donations for an event. A donation is its own aggregate,
  so a donation change never touches the event and never causes a conflict on it.

  @unit @REQ-3
  Scenario: Recording a donation keeps the row version of the event
    Given an event of community A with a known row version
    When a manager of community A records a donation for the event
    Then the donation is stored
    And the row version of the event is unchanged

  @unit @REQ-4
  Scenario: Correcting a donation keeps the row version of the event
    Given an event of community A with a donation of 6 loaves
    And the row version of the event is known
    When a manager of community A corrects the donation to 9 loaves
    Then the donation has 9 loaves
    And the row version of the event is unchanged

  @unit @REQ-5
  Scenario: A donation for an event of another community is not found
    Given an event of community B
    When a manager of community A records a donation for that event
    Then the answer is 404 with the code EventNotFound
    And no donation is stored

  @unit @REQ-6
  Scenario: A correction for an event of another community is not found
    Given an event of community B with a donation
    When a manager of community A corrects the donation at that event
    Then the answer is 404 with the code EventNotFound
    And the donation quantity is unchanged

  @unit @REQ-7
  Scenario: A donation of another community or another event is not found
    Given an event of community A
    And a donation that belongs to another community or another event
    When a manager of community A corrects that donation at the event
    Then the answer is 404 with the code DonationNotFound

  @unit @REQ-8
  Scenario: Two parallel corrections of the same donation give one conflict
    Given an event of community A with a donation of 6 loaves
    When two managers correct the donation at the same time, to 9 and to 12 loaves
    Then one correction is answered with 200
    And the other correction is answered with 409 for the entity Donations
    And the donation has the quantity of the correction that was answered with 200

  @unit @REQ-1 @REQ-2
  Scenario: Donation is an aggregate root and the event does not hold donations
    Given the soup kitchen domain model
    When I inspect the donation and the event types
    Then a donation is an aggregate root that holds the id of its event
    And the event has no member that refers to a donation

  @unit @REQ-9
  Scenario: Recording a donation raises the donation received event
    Given an event of community A
    When a manager of community A records 6 loaves from Grace for the event
    Then a donation received event is dispatched after the commit with the event, Grace, the loaves, 6 and community A

  @unit @REQ-10
  Scenario: Correcting a donation raises the quantity corrected event
    Given an event of community A with a donation of 6 loaves
    When a manager of community A corrects the donation to 9 loaves
    Then a donation quantity corrected event is dispatched after the commit with the previous quantity 6 and the new quantity 9

  @unit @REQ-11
  Scenario: A correction to a quantity that is not positive is a validation error
    Given an event of community A with a donation of 6 loaves
    When a manager of community A corrects the donation to 0 loaves
    Then the answer is a validation error for the quantity
    And the donation still has 6 loaves
    And nothing is saved

  @unit @REQ-12
  Scenario: Deleting an event soft-deletes its donations
    Given an event with donations
    When the event is deleted
    Then the donations of the event are soft-deleted

  @unit @REQ-13
  Scenario: The event still guards its guest capacity
    Given an event with room for 4 guests and 3 registered guests
    When a guest registers for 2 people
    Then the registration is rejected because the capacity would be exceeded
