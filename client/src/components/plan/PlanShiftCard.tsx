import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, Text, View } from 'react-native';

import type { AssignmentSummary, PlanShift, Requirement } from '@/api';
import { formatRange } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';
import { Badge, Button, IconButton } from '../ui';

export interface PlanShiftActions {
  onEdit?: () => void;
  onDelete?: () => void;
  onAssign?: (requirement: Requirement) => void;
  onRemoveAssignment?: (assignment: AssignmentSummary, requirement: Requirement) => void;
  assignLabel?: string;
  busyAssignmentId?: number | null;
}

// Plandaki tek vardiya: saat, tür ve her görev için gereken / atanan / eksik kişi.
export function PlanShiftCard({ shift, actions = {} }: { shift: PlanShift; actions?: PlanShiftActions }) {
  const isNight = shift.shiftType === 'Night';
  const open = shift.requirements.reduce((sum, requirement) => sum + requirement.open, 0);
  const timeText = formatRange(shift.start, shift.end);

  return (
    <View className={`gap-3 rounded-xl border bg-white p-3 ${open > 0 ? 'border-amber-300' : 'border-ink-200'}`}>
      <View className="flex-row items-center gap-3">
        <View className={`h-9 w-9 items-center justify-center rounded-lg ${isNight ? 'bg-ink-900' : 'bg-amber-100'}`}>
          <Ionicons name={isNight ? 'moon' : 'sunny'} size={18} color={isNight ? '#ffffff' : '#92400e'} />
        </View>
        <View className="flex-1 gap-1">
          <Text className="text-base font-semibold text-ink-900">{timeText}</Text>
          <View className="flex-row flex-wrap items-center gap-2">
            <Text className="text-xs text-ink-500">{SHIFT_TYPE_LABEL[shift.shiftType]} vardiyası</Text>
            {open > 0 ? <Badge label={`${open} eksik`} tone="warning" /> : <Badge label="Tam" tone="success" />}
          </View>
        </View>
        {actions.onEdit ? <IconButton icon="create-outline" accessibilityLabel={`${timeText} vardiyasını düzenle`} onPress={actions.onEdit} /> : null}
        {actions.onDelete ? <IconButton icon="trash-outline" accessibilityLabel={`${timeText} vardiyasını sil`} onPress={actions.onDelete} /> : null}
      </View>

      {shift.requirements.map((requirement) => (
        <View key={requirement.duty} className="gap-2 border-t border-ink-100 pt-2">
          <View className="flex-row flex-wrap items-center gap-2">
            <Text className="text-sm font-semibold text-ink-700">Görev {requirement.duty}</Text>
            <Text className="text-sm text-ink-700">
              {requirement.assigned}/{requirement.required} kişi
            </Text>
            {requirement.open > 0 ? <Text className="text-sm font-semibold text-amber-900">· {requirement.open} kişi eksik</Text> : null}
          </View>
          {requirement.assignments.length > 0 ? (
            <View className="flex-row flex-wrap gap-2">
              {requirement.assignments.map((assignment) => (
                <View key={assignment.id} className="flex-row items-center gap-1 rounded-full bg-brand-50 py-1 pl-3 pr-1">
                  <Text className="text-sm text-brand-800">
                    {assignment.fullName} · {assignment.employeeCode}
                  </Text>
                  {actions.onRemoveAssignment ? (
                    <Pressable
                      accessibilityRole="button"
                      accessibilityLabel={`${assignment.fullName} kişisini vardiyadan çıkar`}
                      disabled={actions.busyAssignmentId === assignment.id}
                      onPress={() => actions.onRemoveAssignment?.(assignment, requirement)}
                      hitSlop={8}
                      className="h-8 w-8 items-center justify-center rounded-full active:bg-brand-100"
                    >
                      <Ionicons name="close" size={18} color="#1c5c3b" />
                    </Pressable>
                  ) : (
                    <View className="w-2" />
                  )}
                </View>
              ))}
            </View>
          ) : (
            <Text className="text-sm text-ink-500">Atanan yok.</Text>
          )}
          {actions.onAssign && requirement.open > 0 ? (
            <Button
              label={actions.assignLabel ?? 'Kişi ata'}
              icon="person-add-outline"
              variant="secondary"
              compact
              onPress={() => actions.onAssign?.(requirement)}
            />
          ) : null}
        </View>
      ))}
    </View>
  );
}
