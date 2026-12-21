import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, Text, View } from 'react-native';

import { errorMessage, type AppNotification, type NotificationKind } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Badge, Button, EmptyState, Notice, Screen, type IconName } from '@/components/ui';
import { formatTimestamp } from '@/lib/dates';
import { NOTIFICATION_KIND_LABEL } from '@/lib/labels';
import { useMarkRead, useNotifications } from '@/lib/useNotifications';

const KIND_ICON: Record<NotificationKind, IconName> = {
  SchedulePublished: 'calendar-outline',
  RequestDecided: 'document-text-outline',
  AbsenceVerified: 'medkit-outline',
};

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
            icon="checkmark-done-outline"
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
            icon="notifications-off-outline"
            title="Henüz bildirimin yok"
            description="Plan yayımlanınca veya talebin karara bağlanınca burada görürsün."
          />
        }
      >
        {(list) => (
          <View className="gap-2">
            {list.map((notification) => (
              <NotificationRow
                key={notification.id}
                notification={notification}
                onMarkRead={() => markRead.mutate([notification.id])}
              />
            ))}
          </View>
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
      className={`flex-row gap-3 rounded-xl border p-4 ${unread ? 'border-brand-200 bg-brand-50 active:bg-brand-100' : 'border-ink-200 bg-white'}`}
    >
      <View className={`h-10 w-10 items-center justify-center rounded-full ${unread ? 'bg-brand-600' : 'bg-ink-200'}`}>
        <Ionicons name={KIND_ICON[notification.kind]} size={20} color={unread ? '#ffffff' : '#71717a'} />
      </View>
      <View className="flex-1 gap-1">
        <View className="flex-row flex-wrap items-center gap-2">
          <Text className="text-xs font-semibold text-ink-500">{NOTIFICATION_KIND_LABEL[notification.kind]}</Text>
          {unread ? <Badge label="Yeni" tone="brand" /> : null}
        </View>
        <Text className={`text-base ${unread ? 'font-semibold text-ink-900' : 'text-ink-700'}`}>{notification.message}</Text>
        <Text className="text-xs text-ink-500">{formatTimestamp(notification.createdAt)}</Text>
        {unread ? <Text className="text-xs font-medium text-brand-700">Okundu işaretlemek için dokun</Text> : null}
      </View>
    </Pressable>
  );
}
