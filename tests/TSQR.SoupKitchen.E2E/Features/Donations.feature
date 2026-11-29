@e2e
Feature: Soup kitchen donations
  Donors give food and supplies for an event. The kitchen records each donation.

  @api @REQ-4
  Scenario: A user records a donation for an event
    Given I am signed in as the admin
    And an event named "Donation night" exists
    When I record a donation of 12 "tins of tomatoes" from "Green Grocer" at the event
    Then the response status is 200
    And the response JSON has "id"
    When I list the donations of the event
    Then the response status is 200
    And the response JSON "totalCount" is "1"
    And the response JSON "items.0.donorName" is "Green Grocer"
    And the response JSON "items.0.item" is "tins of tomatoes"
    And the response JSON "items.0.quantity" is "12"
