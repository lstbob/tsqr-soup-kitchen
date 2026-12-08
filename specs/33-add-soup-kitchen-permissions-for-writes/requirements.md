# Requirements

- REQ-1 (unwanted): If a caller without the soupkitchen.manage permission creates, updates, activates, completes or cancels an event, then the soup-kitchen API shall respond with 403 Forbidden.
- REQ-2 (unwanted): If a caller without the soupkitchen.manage permission lists guests, then the soup-kitchen API shall respond with 403 Forbidden.
- REQ-3 (unwanted): If a caller without the soupkitchen.manage permission registers, confirms or cancels a guest, records a meal, or records or corrects a donation, then the soup-kitchen API shall respond with 403 Forbidden.
- REQ-4 (unwanted): If a caller without the soupkitchen.manage permission registers, confirms or cancels a volunteer, then the soup-kitchen API shall respond with 403 Forbidden.
- REQ-5 (event): When a caller with the soupkitchen.manage permission and a valid community claim creates an event, registers or lists guests, or registers a volunteer, the soup-kitchen API shall process the request and respond with 200 OK.
- REQ-6 (event): When a community member without the soupkitchen.manage permission lists events, opens an event, or lists meals, volunteers, donations or dashboard stats, the soup-kitchen API shall respond with 200 OK.
- REQ-7 (unwanted): If a caller with the soupkitchen.manage permission has no valid community claim, then the soup-kitchen API shall respond with 403 Forbidden to writes and to the guest list.
- REQ-8 (ubiquitous): The soup-kitchen API shall require the soupkitchen.manage permission on every POST endpoint.
