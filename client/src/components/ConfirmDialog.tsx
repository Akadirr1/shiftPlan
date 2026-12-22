import type { ReactNode } from 'react';
import { Modal, Pressable, View } from 'react-native';

import { RAISED_SHADOW } from '@/lib/theme';
import { Text } from './Text';
import { Button, IconTile } from './ui';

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
      <Pressable accessibilityLabel="Pencereyi kapat" onPress={onCancel} className="flex-1 items-center justify-center bg-brand-950/60 p-4">
        <Pressable onPress={() => {}} style={RAISED_SHADOW} className="w-full max-w-md gap-4 rounded-3xl bg-white p-6">
          <IconTile icon={destructive ? 'alert' : 'help'} tone={destructive ? 'danger' : 'success'} />
          <Text className="font-display text-2xl text-ink-900">{title}</Text>
          {message ? <Text className="text-base text-ink-700">{message}</Text> : null}
          {children}
          <View className="flex-row flex-wrap justify-end gap-2">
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
