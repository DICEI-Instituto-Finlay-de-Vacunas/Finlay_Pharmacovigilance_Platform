import { all, remove, removeWhere } from './db';
import { deleteDraftsOf } from './drafts';
import type { OutboxItem } from './outbox';

/** Deletes what a member of staff leaves on this device when signing out. */
export const clearStaffData = async (userId: string) => {
  await deleteDraftsOf(`review:${userId}:`);
  await deleteDraftsOf(`staff:${userId}`);
  await removeWhere('cache', `user:${userId}:`);
  for (const item of await all<OutboxItem>('outbox')) if (item.owner === userId) await remove('outbox', item.id);
};

/** Deletes what a family wrote or sent from this device. */
export const clearFamilyData = async () => {
  await deleteDraftsOf('report:');
  for (const item of await all<OutboxItem>('outbox')) if (!item.owner) await remove('outbox', item.id);
};
