Feature: Soup Kitchen image runs as a non-root user
  The runtime stage of the Dockerfile sets a numeric non-root user.

  @unit @REQ-1
  Scenario: The runtime stage sets the built-in app user before the entrypoint
    Given the Dockerfile of the Soup Kitchen service
    When I read the runtime stage
    Then the runtime stage sets the user to the built-in app user id
    And the user instruction comes before the entrypoint instruction

  @unit @REQ-1
  Scenario: The runtime stage does not use root
    Given the Dockerfile of the Soup Kitchen service
    When I read the runtime stage
    Then the user of the runtime stage is not root and not 0

  @unit @REQ-3
  Scenario: The build stage stays unchanged
    Given the Dockerfile of the Soup Kitchen service
    When I read the build stage
    Then the build stage has no user instruction
