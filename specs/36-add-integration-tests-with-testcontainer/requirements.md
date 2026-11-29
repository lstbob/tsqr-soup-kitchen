# Requirements

- REQ-1 (ubiquitous): The integration test suite shall run the Soup Kitchen WebApi in memory against a PostgreSQL 16 container whose schema comes from the soup-kitchen scripts in tsqr-deploy/infra/.
- REQ-2 (event): When a test sends an authenticated command to create an event, meal, volunteer, donation or guest, the integration test suite shall show that the Soup Kitchen WebApi returns status 200 with the new id and that the row is readable through the matching list or detail query.
- REQ-3 (event): When a test requests a page of events, meals, volunteers, donations or guests, the integration test suite shall show that the Soup Kitchen WebApi returns the requested page, the total count, and only the rows of the community in the token.
- REQ-4 (event): When a test requests the dashboard statistics, the integration test suite shall show that the counts include only the rows of the community in the token.
- REQ-5 (unwanted): If the row version (xmin) of an event changes between the load and the update of a request, then the integration test suite shall show that the Soup Kitchen WebApi returns status 409 with the entity name Events and leaves the event unchanged.
- REQ-6 (unwanted): If a request has a valid token without a community_id claim, then the integration test suite shall show that the Soup Kitchen WebApi returns status 403.
- REQ-7 (unwanted): If a request has no token or a token for another audience, then the integration test suite shall show that the Soup Kitchen WebApi returns status 401.
- REQ-8 (unwanted): If a request has a valid token without the permission that a protected route requires, then the integration test suite shall show that the Soup Kitchen WebApi returns status 403.
- REQ-9 (event): When a request has a valid token that holds the permission that a protected route requires, the integration test suite shall show that the Soup Kitchen WebApi returns status 200.
- REQ-10 (ubiquitous): The integration test suite shall use only test types whose fully qualified name contains Integration, so that the unit gate does not run them.
