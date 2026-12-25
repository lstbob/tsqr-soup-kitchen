@e2e
Feature: Donations are their own aggregate
  The kitchen records donations for an event. A donation is its own aggregate,
  so a donation change never touches the event and never causes a conflict on it.

  @api @REQ-14
  Scenario: A coordinator records a donation for an event
    Given I am signed in as the admin
    And an event named "Donation aggregate night" exists
    When I record a donation of 12 "tins of tomatoes" from "Green Grocer" at the event
    Then the response status is 200
    And the response JSON has "id"
    When I list the donations of the event
    Then the response status is 200
    And the response JSON "totalCount" is "1"
    And the response JSON "items.0.quantity" is "12"

  @api @REQ-4
  Scenario: A coordinator corrects the quantity of a donation
    Given I am signed in as the admin
    And an event named "Correction night" exists
    And I record a donation of 12 "loaves of bread" from "Corner Bakery" at the event
    When I correct the quantity of the donation to 20
    Then the response status is 200
    When I list the donations of the event
    Then the response JSON "items.0.quantity" is "20"

  @api @REQ-11
  Scenario: A correction to zero is rejected and the quantity stays
    Given I am signed in as the admin
    And an event named "Zero correction night" exists
    And I record a donation of 5 "bags of rice" from "Food Bank" at the event
    When I correct the quantity of the donation to 0
    Then the response status is 400
    When I list the donations of the event
    Then the response JSON "items.0.quantity" is "5"

  @api @REQ-5
  Scenario: A donation for an event that does not exist is not found
    Given I am signed in as the admin
    When I record a donation of 3 "jars of honey" from "Bee Farm" at an event that does not exist
    Then the response status is 404
    And the response JSON "code" is "EventNotFound"

  @api @REQ-7
  Scenario: A correction of a donation that does not exist is not found
    Given I am signed in as the admin
    And an event named "Missing donation night" exists
    When I correct the quantity of a donation that does not exist at the event to 4
    Then the response status is 404
    And the response JSON "code" is "DonationNotFound"
