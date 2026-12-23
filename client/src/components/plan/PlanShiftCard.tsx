import Ionicons from '@expo/vector-icons/Ionicons';
import { View } from 'react-native';

import type { AssignmentSummary, PlanShift, Requirement } from '@/api';
import { formatRange } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';
import { COLORS } from '@/lib/theme';
import { SHIFT_ICON } from '../ShiftSummary';
import { Text } from '../Text';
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
  const timeText = formatRange(shift.start, shift.end);
  const assignLabel = actions.assignLabel ?? 'Kişi ata';

  return (
    <View className="rounded-card border border-line bg-surface px-5 pb-2 pt-3">
      <View className="min-h-[44px] flex-row items-center">
        <View className="flex-1">
          <Text className="font-display text-lg text-ink">{timeText}</Text>
          <View className="flex-row items-center gap-1.5">
            <Ionicons name={SHIFT_ICON[shift.shiftType]} size={15} color={COLORS.muted} />
            <Text className="text-sm text-muted">{SHIFT_TYPE_LABEL[shift.shiftType]}</Text>
          </View>
        </View>
        {actions.onEdit ? <IconButton icon="create-outline" accessibilityLabel={`${timeText} vardiyasını düzenle`} onPress={actions.onEdit} /> : null}
        {actions.onDelete ? <IconButton icon="trash-outline" accessibilityLabel={`${timeText} vardiyasını sil`} onPress={actions.onDelete} /> : null}
      </View>

      {shift.requirements.map((requirement) => (
        <View key={requirement.duty} className="mt-3 gap-1 border-t border-line py-3">
          <View className="min-h-[24px] flex-row items-center gap-2">
            <Text className="flex-1 font-semibold text-sm text-ink">Görev {requirement.duty}</Text>
            {requirement.open > 0 ? <Badge label={`${requirement.open} eksik`} tone="warning" /> : null}
            <Text className="text-sm text-muted">
              {requirement.assigned}/{requirement.required} kişi
            </Text>
          </View>
          {requirement.assignments.map((assignment) => (
            <View key={assignment.id} className="flex-row items-center gap-3">
              <Text className="flex-1 text-base text-ink">
                {assignment.fullName} <Text className="text-sm text-muted">{assignment.employeeCode}</Text>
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
          {requirement.assignments.length === 0 ? <Text className="py-1 text-sm text-muted">Henüz kimse atanmadı.</Text> : null}
          {actions.onAssign && requirement.open > 0 ? (
            <View className="mt-1 self-start">
              <Button
                label={assignLabel}
                accessibilityLabel={`${assignLabel}, Görev ${requirement.duty}`}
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
