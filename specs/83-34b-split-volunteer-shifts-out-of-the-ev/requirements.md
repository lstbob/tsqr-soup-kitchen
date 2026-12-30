# Requirements

- REQ-1 (ubiquitous): The Soup Kitchen service shall keep each volunteer shift as its own aggregate root that references its event by EventId.
- REQ-2 (ubiquitous): The Soup Kitchen service shall keep the Event aggregate free of any field, property or method that references Volunteer or VolunteerShift.
- REQ-3 (event): When a manager signs up a member as a volunteer for an event of the manager's community, the Soup Kitchen service shall store the volunteer shift without changing the row version of the event.
- REQ-4 (event): When a manager confirms or cancels a volunteer shift, the Soup Kitchen service shall store the new status of the shift without changing the row version of the event.
- REQ-5 (unwanted): If the member already has a volunteer shift for the event that is not cancelled, then the Soup Kitchen service shall reject the sign-up with HTTP 400 and the message 'Member is already signed up for this event.'.
- REQ-6 (unwanted): If two sign-ups of the same member for the same event run in parallel, then the Soup Kitchen service shall store exactly one active volunteer shift and answer the other sign-up with the HTTP 400 duplicate sign-up validation error.
- REQ-7 (state): While the member's earlier volunteer shift for the event is cancelled, the Soup Kitchen service shall accept a new sign-up of that member for the event.
- REQ-8 (unwanted): If a manager signs up a volunteer for an event that does not exist in the manager's community, then the Soup Kitchen service shall answer HTTP 400 with the code CreateFailed.
- REQ-9 (unwanted): If a manager confirms or cancels a volunteer shift at an event that does not exist in the manager's community, then the Soup Kitchen service shall answer HTTP 404 with the code EventNotFound.
- REQ-10 (unwanted): If the volunteer shift to confirm or cancel does not exist, belongs to another community, or belongs to another event than the event in the request, then the Soup Kitchen service shall answer HTTP 404 with the code VolunteerNotFound.
- REQ-11 (unwanted): If the row version of a volunteer shift changed after it was loaded, then the Soup Kitchen service shall reject the update with a concurrency conflict for the entity Volunteers (HTTP 409).
- REQ-12 (event): When a volunteer sign-up is stored, the Soup Kitchen service shall dispatch a VolunteerSignedUpDomainEvent after the commit with the event id, member id, role and community id.
- REQ-13 (event): When an event is deleted, the Soup Kitchen service shall soft-delete the volunteer shifts of that event.
- REQ-14 (unwanted): If a guest registration would exceed the maximum guests of the event, then the Soup Kitchen service shall reject the registration.
- REQ-15 (unwanted): If a manager confirms a volunteer shift that is not pending or cancels a shift that is already cancelled, then the Soup Kitchen service shall answer HTTP 400 with the code TransitionFailed and keep the status of the shift.
- REQ-16 (event): When a manager signs up a member as a volunteer for an event, the Soup Kitchen service shall answer HTTP 200 with the volunteer id and list the pending shift under the event.
