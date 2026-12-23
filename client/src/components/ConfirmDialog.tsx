import type { ReactNode } from 'react';
import { Modal, Pressable, View } from 'react-native';

import { Text } from './Text';
import { Button } from './ui';

// Alert.alert web'de çalışmadığı için onay penceresi kendi bileşenimizdir.
export function ConfirmDialog({
  visible,
  title,
  message,
  confirmLabel,
  cancelLabel = 'Vazgeç',
  destructive = false,
  loading = false,
  onConfirm,
  onCancel,
  children,
}: {
  visible: boolean;
  title: string;
  message?: string;
  confirmLabel: string;
  cancelLabel?: string;
  destructive?: boolean;
  loading?: boolean;
  onConfirm: () => void;
  onCancel: () => void;
  children?: ReactNode;
}) {
  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={onCancel}>
      <Pressable accessibilityLabel="Pencereyi kapat" onPress={onCancel} className="flex-1 items-center justify-center bg-sidebar/60 p-4">
        <Pressable onPress={() => {}} className="w-full max-w-md gap-3 rounded-card border border-line bg-surface p-6">
          <Text className="font-display text-xl text-ink">{title}</Text>
          {message ? <Text className="text-base text-muted">{message}</Text> : null}
          {children}
          <View className="mt-2 flex-row flex-wrap justify-end gap-2">
            <Button label={cancelLabel} variant="secondary" onPress={onCancel} disabled={loading} />
            <Button
              label={confirmLabel}
              variant={destructive ? 'danger' : 'primary'}
              onPress={onConfirm}
              loading={loading}
            />
          </View>
        </Pressable>
      </Pressable>
    </Modal>
  );
}
