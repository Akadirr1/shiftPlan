import { Pressable, View } from 'react-native';

import { errorMessage, type AppNotification } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Text } from '@/components/Text';
import { Badge, Button, EmptyState, Notice, Panel, Screen } from '@/components/ui';
import { formatTimestamp } from '@/lib/dates';
import { NOTIFICATION_KIND_LABEL } from '@/lib/labels';
import { useMarkRead, useNotifications } from '@/lib/useNotifications';

export default function NotificationsScreen() {
  const notifications = useNotifications();
  const markRead = useMarkRead();
  const unread = notifications.data?.filter((notification) => !notification.isRead) ?? [];

  return (
    <Screen wide refreshing={notifications.isRefetching} onRefresh={() => void notifications.refetch()}>
      <View className="min-h-[40px] flex-row flex-wrap items-center justify-between gap-2">
        <Text accessibilityRole="header" className="font-semibold text-base text-ink">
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
      <Text className="text-sm text-muted">Liste 30 saniyede bir kendiliğinden yenilenir.</Text>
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
      className={`gap-1 px-5 py-4 ${unread ? 'hover:bg-hover active:bg-hover' : ''}`}
    >
      <View className="flex-row items-center justify-between gap-2">
        <Text className="text-sm text-muted">
          {NOTIFICATION_KIND_LABEL[notification.kind]} · {formatTimestamp(notification.createdAt)}
        </Text>
        {unread ? <Badge label="Yeni" tone="warning" /> : null}
      </View>
      <Text className={`text-base ${unread ? 'font-semibold text-ink' : 'text-muted'}`}>{notification.message}</Text>
      {unread ? <Text className="text-sm text-muted underline">Okundu işaretlemek için dokun</Text> : null}
    </Pressable>
  );
}
