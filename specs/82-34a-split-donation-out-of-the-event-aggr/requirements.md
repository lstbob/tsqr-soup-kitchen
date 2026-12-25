# Requirements

- REQ-1 (ubiquitous): The Soup Kitchen service shall keep each donation as its own aggregate root that references its event by EventId.
- REQ-2 (ubiquitous): The Soup Kitchen service shall keep the Event aggregate free of any field, property or method that references Donation.
- REQ-3 (event): When a manager records a donation for an event of the manager's community, the Soup Kitchen service shall store the donation without changing the row version of the event.
- REQ-4 (event): When a manager corrects the quantity of a donation, the Soup Kitchen service shall store the new quantity without changing the row version of the event.
- REQ-5 (unwanted): If a manager records a donation for an event that does not exist in the manager's community, then the Soup Kitchen service shall answer 404 with the code EventNotFound.
- REQ-6 (unwanted): If a manager corrects a donation for an event that does not exist in the manager's community, then the Soup Kitchen service shall answer 404 with the code EventNotFound.
- REQ-7 (unwanted): If the donation to correct does not exist, belongs to another community, or belongs to another event than the event in the request, then the Soup Kitchen service shall answer 404 with the code DonationNotFound.
- REQ-8 (unwanted): If two corrections of the same donation run in parallel, then the Soup Kitchen service shall commit one correction and answer 409 to the other.
- REQ-9 (event): When a donation is recorded, the Soup Kitchen service shall dispatch a DonationReceivedDomainEvent after the commit with the event id, donor name, item, quantity and community id.
- REQ-10 (event): When a donation quantity is corrected, the Soup Kitchen service shall dispatch a DonationQuantityCorrectedDomainEvent after the commit with the event id, donation id, previous quantity, new quantity and community id.
- REQ-11 (unwanted): If a manager corrects a donation to a quantity that is not positive, then the Soup Kitchen service shall answer 400 and keep the stored quantity.
- REQ-12 (event): When an event is deleted, the Soup Kitchen service shall soft-delete the donations of that event.
- REQ-13 (unwanted): If a guest registration would exceed the maximum guests of the event, then the Soup Kitchen service shall reject the registration.
- REQ-14 (event): When a manager records a donation, the Soup Kitchen service shall answer 200 with the donation id and list the donation under the event.
