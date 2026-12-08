Feature: Soup-kitchen management permission
  Changes to soup-kitchen data and the guest list need the soupkitchen.manage permission.
  Other reads need only membership of the community.

  @unit @REQ-1
  Scenario Outline: A member without management rights cannot change an event
    Given a community member without soup-kitchen management rights
    When they <action> an event
    Then the request is forbidden

    Examples:
      | action   |
      | create   |
      | update   |
      | activate |
      | complete |
      | cancel   |

  @unit @REQ-2
  Scenario: A member without management rights cannot list guests
    Given a community member without soup-kitchen management rights
    When they list the guests
    Then the request is forbidden

  @unit @REQ-3
  Scenario Outline: A member without management rights cannot change guests, meals or donations
    Given a community member without soup-kitchen management rights
    When they <action>
    Then the request is forbidden

    Examples:
      | action                       |
      | register a guest             |
      | confirm a guest              |
      | cancel a guest               |
      | record a meal                |
      | record a donation            |
      | correct a donation quantity  |

  @unit @REQ-4
  Scenario Outline: A member without management rights cannot manage volunteers
    Given a community member without soup-kitchen management rights
    When they <action>
    Then the request is forbidden

    Examples:
      | action                 |
      | register a volunteer   |
      | confirm a volunteer    |
      | cancel a volunteer     |

  @unit @REQ-5
  Scenario: A manager creates an event and lists guests
    Given a soup-kitchen manager of the community
    When they create an event
    Then the event is created
    And they can list the guests

  @unit @REQ-6
  Scenario Outline: A member without management rights still reads community data
    Given a community member without soup-kitchen management rights
    When they <action>
    Then the request succeeds

    Examples:
      | action                  |
      | list the events         |
      | list the meals          |
      | list the volunteers     |
      | list the donations      |
      | view the dashboard stats |

  @unit @REQ-7
  Scenario: A manager without a community cannot write or list guests
    Given a soup-kitchen manager without a community
    When they create an event
    Then the request is forbidden
    And listing the guests is forbidden

  @unit @REQ-8
  Scenario: No change endpoint is left open to regular members
    Given every change endpoint of the soup-kitchen service
    When I check who may call each endpoint
    Then each endpoint needs soup-kitchen management rights
    And each endpoint still needs membership of the community
