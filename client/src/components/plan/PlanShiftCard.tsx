import Ionicons from '@expo/vector-icons/Ionicons';
import { Text, View } from 'react-native';

import type { AssignmentSummary, PlanShift, Requirement } from '@/api';
import { formatRange } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';
import { Avatar, Badge, Button, IconButton, ProgressBar } from '../ui';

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
  const open = shift.requirements.reduce((sum, requirement) => sum + requirement.open, 0);
  const timeText = formatRange(shift.start, shift.end);
  const isNight = shift.shiftType === 'Night';

  return (
    <View className={`overflow-hidden rounded-xl border border-l-4 bg-white ${isNight ? 'border-ink-200 border-l-ink-800' : 'border-ink-200 border-l-amber-400'}`}>
      <View className="flex-row items-center gap-1 px-4 pb-2 pt-3">
        <View className="flex-1 gap-1">
          <Text className="text-lg font-bold text-ink-900" style={{ fontVariant: ['tabular-nums'] }}>
            {timeText}
          </Text>
          <View className="flex-row flex-wrap items-center gap-2">
            <View className="flex-row items-center gap-1">
              <Ionicons name={isNight ? 'moon' : 'sunny'} size={13} color={isNight ? '#3f3f46' : '#d97706'} />
              <Text className="text-sm text-ink-500">{SHIFT_TYPE_LABEL[shift.shiftType]}</Text>
            </View>
            {open > 0 ? <Badge label={`${open} eksik`} tone="warning" /> : <Badge label="Tam" tone="success" />}
          </View>
        </View>
        {actions.onEdit ? <IconButton icon="create-outline" accessibilityLabel={`${timeText} vardiyasını düzenle`} onPress={actions.onEdit} /> : null}
        {actions.onDelete ? <IconButton icon="trash-outline" accessibilityLabel={`${timeText} vardiyasını sil`} onPress={actions.onDelete} /> : null}
      </View>

      {shift.requirements.map((requirement) => (
        <View key={requirement.duty} className="gap-2 border-t border-ink-100 px-4 py-3">
          <View className="flex-row items-center justify-between gap-2">
            <Text className="text-sm font-bold text-ink-900">Görev {requirement.duty}</Text>
            <Text className={`text-sm font-semibold ${requirement.open > 0 ? 'text-amber-800' : 'text-brand-700'}`} style={{ fontVariant: ['tabular-nums'] }}>
              {requirement.assigned}/{requirement.required} kişi
              {requirement.open > 0 ? ` · ${requirement.open} eksik` : ''}
            </Text>
          </View>
          <ProgressBar value={requirement.assigned} total={requirement.required} />
          {requirement.assignments.map((assignment) => (
            <View key={assignment.id} className="min-h-[40px] flex-row items-center gap-2">
              <Avatar fullName={assignment.fullName} code={assignment.employeeCode} size="sm" />
              <Text className="flex-1 text-base text-ink-900">
                {assignment.fullName} <Text className="text-sm text-ink-500">{assignment.employeeCode}</Text>
              </Text>
              {actions.onRemoveAssignment ? (
                <IconButton
                  icon="close"
                  accessibilityLabel={`${assignment.fullName} kişisini vardiyadan çıkar`}
                  disabled={actions.busyAssignmentId === assignment.id}
                  onPress={() => actions.onRemoveAssignment?.(assignment, requirement)}
                />
              ) : null}
            </View>
          ))}
          {requirement.assignments.length === 0 ? <Text className="text-sm text-ink-500">Henüz kimse atanmadı.</Text> : null}
          {actions.onAssign && requirement.open > 0 ? (
            <View className="self-start">
              <Button
                label={actions.assignLabel ?? 'Kişi ata'}
                variant="secondary"
                compact
                onPress={() => actions.onAssign?.(requirement)}
              />
            </View>
          ) : null}
        </View>
      ))}
    </View>
  );
}
