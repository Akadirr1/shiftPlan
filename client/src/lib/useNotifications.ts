import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { api, type AppNotification } from '@/api';

const NOTIFICATIONS_KEY = ['me', 'notifications'] as const;

// Bildirimler 30 saniyede bir yenilenir (yol haritası, Bildirim). Sekmedeki sayı da bu sorgudan gelir.
export function useNotifications() {
  return useQuery({
    queryKey: NOTIFICATIONS_KEY,
    queryFn: () => api.getMyNotifications(),
    refetchInterval: 30_000,
    refetchIntervalInBackground: false,
    select: (list) => [...list].sort((first, second) => second.createdAt.localeCompare(first.createdAt) || second.id - first.id),
  });
}

export function useUnreadCount(): number {
  const notifications = useNotifications();
  return notifications.data?.filter((notification) => !notification.isRead).length ?? 0;
}

export function useMarkRead() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async (ids: number[]) => {
      for (const id of ids) {
        await api.markNotificationRead(id);
      }
    },
    // İşaret hemen kalkar; sunucu hata verirse liste eski hâline döner.
    onMutate: async (ids) => {
      await queryClient.cancelQueries({ queryKey: NOTIFICATIONS_KEY });
      const previous = queryClient.getQueryData<AppNotification[]>(NOTIFICATIONS_KEY);
      queryClient.setQueryData<AppNotification[]>(NOTIFICATIONS_KEY, (list) =>
        list?.map((notification) => (ids.includes(notification.id) ? { ...notification, isRead: true } : notification)),
      );
      return { previous };
    },
    onError: (_error, _ids, context) => {
      if (context?.previous) {
        queryClient.setQueryData(NOTIFICATIONS_KEY, context.previous);
      }
    },
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: NOTIFICATIONS_KEY });
    },
  });
}
