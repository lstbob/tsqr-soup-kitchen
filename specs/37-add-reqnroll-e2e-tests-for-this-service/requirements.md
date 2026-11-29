# Requirements

- REQ-1 (event): When a signed-in user requests the list of events, the Soup Kitchen service shall return status 200 with a paged result that contains the events of the community of the user.
- REQ-2 (event): When a signed-in coordinator creates an event with valid details, the Soup Kitchen service shall return status 200 with the id of a new event that has the status Planned.
- REQ-3 (event): When a signed-in user registers a guest for an event, the Soup Kitchen service shall return status 200 with the id of the guest and list the guest for that event.
- REQ-4 (event): When a signed-in user records a donation for an event, the Soup Kitchen service shall return status 200 with the id of the donation and list the donation for that event.
- REQ-5 (unwanted): If the date of a new event is in the past, then the Soup Kitchen service shall reject the request with status 400 and the error code CreateFailed.
- REQ-6 (unwanted): If a guest registration would exceed the maximum guests of the event, then the Soup Kitchen service shall reject the request with status 400 and the error code CreateFailed.
- REQ-7 (unwanted): If a request to list events has no access token, then the Soup Kitchen service shall reject the request with status 401.
- REQ-8 (event): When a signed-in user requests the health route of the Soup Kitchen service through the gateway, the Soup Kitchen service shall return status 200.
