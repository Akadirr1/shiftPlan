import { Pressable, View } from 'react-native';

import { errorMessage, type AppNotification, type NotificationKind } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Text } from '@/components/Text';
import { Badge, Button, Card, EmptyState, IconTile, Notice, Panel, Screen, type IconName, type Tone } from '@/components/ui';
import { formatTimestamp } from '@/lib/dates';
import { NOTIFICATION_KIND_LABEL } from '@/lib/labels';
import { useMarkRead, useNotifications } from '@/lib/useNotifications';

export default function NotificationsScreen() {
  const notifications = useNotifications();
  const markRead = useMarkRead();
  const unread = notifications.data?.filter((notification) => !notification.isRead) ?? [];

  return (
    <Screen refreshing={notifications.isRefetching} onRefresh={() => void notifications.refetch()}>
      <Card className="flex-row flex-wrap items-center justify-between gap-3">
        <View className="flex-row items-center gap-3">
          <IconTile icon="notifications" tone={unread.length > 0 ? 'pending' : 'success'} />
          <Text className="font-bold text-lg text-ink-900">
            {unread.length > 0 ? `${unread.length} okunmamış bildirim` : 'Okunmamış bildirim yok'}
          </Text>
        </View>
        {unread.length > 0 ? (
          <Button
            label="Tümünü okundu işaretle"
            icon="checkmark-done"
            variant="secondary"
            compact
            loading={markRead.isPending}
            onPress={() => markRead.mutate(unread.map((notification) => notification.id))}
          />
        ) : null}
      </Card>

      {markRead.isError ? <Notice tone="danger" title="İşaretlenemedi">{errorMessage(markRead.error)}</Notice> : null}

      <QueryView
        query={notifications}
        isEmpty={(list) => list.length === 0}
        empty={
          <EmptyState
            icon="notifications-off-outline"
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
      <Text className="text-center text-sm text-ink-500">Liste 30 saniyede bir kendiliğinden yenilenir.</Text>
    </Screen>
  );
}

const KIND_STYLE: Record<NotificationKind, { icon: IconName; tone: Tone }> = {
  SchedulePublished: { icon: 'calendar', tone: 'success' },
  RequestDecided: { icon: 'document-text', tone: 'pending' },
  AbsenceVerified: { icon: 'person-remove', tone: 'warning' },
};

function NotificationRow({ notification, onMarkRead }: { notification: AppNotification; onMarkRead: () => void }) {
  const unread = !notification.isRead;
  const kind = KIND_STYLE[notification.kind];
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`${notification.message}${unread ? ', okunmadı. Okundu işaretlemek için dokun.' : ', okundu.'}`}
      disabled={!unread}
      onPress={onMarkRead}
      className={`flex-row gap-3 px-4 py-4 ${unread ? 'bg-brand-50 hover:bg-brand-100 active:bg-brand-100' : ''}`}
    >
      <IconTile icon={kind.icon} tone={kind.tone} />
      <View className="flex-1 gap-1">
        <View className="flex-row flex-wrap items-center gap-2">
          <Text className="text-sm font-semibold text-ink-500">{NOTIFICATION_KIND_LABEL[notification.kind]}</Text>
          {unread ? <Badge label="Yeni" tone="brand" /> : null}
        </View>
        <Text className={`text-base ${unread ? 'font-semibold text-ink-900' : 'text-ink-700'}`}>{notification.message}</Text>
        <Text className="text-sm text-ink-500">{formatTimestamp(notification.createdAt)}</Text>
        {unread ? <Text className="font-medium text-sm text-brand-600">Okundu işaretlemek için dokun</Text> : null}
      </View>
    </Pressable>
  );
}
