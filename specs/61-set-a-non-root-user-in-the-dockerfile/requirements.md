# Requirements

- REQ-1 (ubiquitous): The Soup Kitchen image shall run its main process with a uid that is not 0 when you start it without the --user option.
- REQ-2 (event): When you start the Soup Kitchen image without root, the Soup Kitchen image shall answer status 200 on its health endpoint.
- REQ-3 (ubiquitous): The Soup Kitchen image shall keep the e2e suite of the repository passing.
