import { Pressable, Text, View } from 'react-native';

import { errorMessage, type AppNotification } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Badge, Button, EmptyState, Notice, Panel, Screen } from '@/components/ui';
import { formatTimestamp } from '@/lib/dates';
import { NOTIFICATION_KIND_LABEL } from '@/lib/labels';
import { useMarkRead, useNotifications } from '@/lib/useNotifications';

export default function NotificationsScreen() {
  const notifications = useNotifications();
  const markRead = useMarkRead();
  const unread = notifications.data?.filter((notification) => !notification.isRead) ?? [];

  return (
    <Screen refreshing={notifications.isRefetching} onRefresh={() => void notifications.refetch()}>
      <View className="flex-row flex-wrap items-center justify-between gap-2">
        <Text className="text-base font-semibold text-ink-900">
          {unread.length > 0 ? `${unread.length} okunmamış bildirim` : 'Okunmamış bildirim yok'}
        </Text>
        {unread.length > 0 ? (
          <Button
            label="Tümünü okundu işaretle"
            variant="secondary"
            compact
            loading={markRead.isPending}
            onPress={() => markRead.mutate(unread.map((notification) => notification.id))}
          />
        ) : null}
      </View>

      {markRead.isError ? <Notice tone="danger" title="İşaretlenemedi">{errorMessage(markRead.error)}</Notice> : null}

      <QueryView
        query={notifications}
        isEmpty={(list) => list.length === 0}
        empty={
          <EmptyState
            title="Henüz bildirimin yok"
            description="Plan yayımlanınca veya talebin karara bağlanınca burada görürsün."
          />
        }
      >
        {(list) => (
          <Panel>
            {list.map((notification) => (
              <NotificationRow
                key={notification.id}
                notification={notification}
                onMarkRead={() => markRead.mutate([notification.id])}
              />
            ))}
          </Panel>
        )}
      </QueryView>
      <Text className="text-center text-xs text-ink-500">Liste 30 saniyede bir kendiliğinden yenilenir.</Text>
    </Screen>
  );
}

function NotificationRow({ notification, onMarkRead }: { notification: AppNotification; onMarkRead: () => void }) {
  const unread = !notification.isRead;
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`${notification.message}${unread ? ', okunmadı. Okundu işaretlemek için dokun.' : ', okundu.'}`}
      disabled={!unread}
      onPress={onMarkRead}
      className={`flex-row gap-3 px-4 py-4 ${unread ? 'bg-brand-50 active:bg-brand-100' : ''}`}
    >
      <View className={`mt-2 h-2.5 w-2.5 rounded-full ${unread ? 'bg-brand-600' : 'bg-transparent'}`} />
      <View className="flex-1 gap-1">
        <View className="flex-row flex-wrap items-center gap-2">
          <Text className="text-sm font-semibold text-ink-500">{NOTIFICATION_KIND_LABEL[notification.kind]}</Text>
          {unread ? <Badge label="Yeni" tone="brand" /> : null}
        </View>
        <Text className={`text-base ${unread ? 'font-semibold text-ink-900' : 'text-ink-700'}`}>{notification.message}</Text>
        <Text className="text-sm text-ink-500">{formatTimestamp(notification.createdAt)}</Text>
        {unread ? <Text className="text-sm text-brand-700">Okundu işaretlemek için dokun</Text> : null}
      </View>
    </Pressable>
  );
}
