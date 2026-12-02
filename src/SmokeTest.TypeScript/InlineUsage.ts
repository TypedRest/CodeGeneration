import {InlineSampleClient} from "./generated/inline-sample";
import {InviteResponseStatus} from "./generated/inline-sample/dtos/InviteResponseStatus";
import {DuplicatesResponseMatch} from "./generated/inline-sample/dtos/DuplicatesResponseMatch";

// Inline request and response bodies get types named after their endpoint, with nested inline schemas named after those
export async function invite(client: InlineSampleClient, id: string): Promise<InviteResponseStatus | undefined> {
  const response = await client.contacts.get(id).invite.invoke({message: "Let's share contacts", delivery: {channel: "email"}});
  return response.status;
}

// Arrays of inline objects get a type for their items, named after the singular of the property
export async function findDuplicates(client: InlineSampleClient, threshold: number): Promise<DuplicatesResponseMatch[] | undefined> {
  return (await client.duplicates.invoke({threshold})).matches;
}
