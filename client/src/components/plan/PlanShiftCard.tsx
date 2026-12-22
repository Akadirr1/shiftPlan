import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, View } from 'react-native';

import type { AssignmentSummary, PlanShift, Requirement } from '@/api';
import { formatRange } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';
import { countStaff } from '@/lib/planQueries';
import { CARD_SHADOW, COLORS } from '@/lib/theme';
import { SHIFT_STYLES } from '../ShiftSummary';
import { Text } from '../Text';
import { Avatar, IconButton, ProgressBar } from '../ui';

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
  const { open } = countStaff([shift]);
  const timeText = formatRange(shift.start, shift.end);
  const style = SHIFT_STYLES[shift.shiftType];
  const actionColor = shift.shiftType === 'Night' ? COLORS.brand200 : COLORS.ink900;

  return (
    <View style={CARD_SHADOW} className="rounded-2xl bg-white">
      <View className={`flex-row items-center gap-3 rounded-t-2xl px-4 py-3 ${style.box}`}>
        <Ionicons name={style.icon} size={26} color={style.iconColor} />
        <View className="flex-1">
          <Text className={`font-display text-xl ${style.text}`}>{timeText}</Text>
          <Text className={`font-medium text-sm ${style.meta}`}>
            {SHIFT_TYPE_LABEL[shift.shiftType]} · {open > 0 ? `${open} kişi eksik` : 'kadro tam'}
          </Text>
        </View>
        {actions.onEdit ? <IconButton icon="create-outline" color={actionColor} accessibilityLabel={`${timeText} vardiyasını düzenle`} onPress={actions.onEdit} /> : null}
        {actions.onDelete ? <IconButton icon="trash-outline" color={actionColor} accessibilityLabel={`${timeText} vardiyasını sil`} onPress={actions.onDelete} /> : null}
      </View>

      {shift.requirements.map((requirement, index) => (
        <View key={requirement.duty} className={`gap-3 px-4 py-4 ${index > 0 ? 'border-t border-ink-100' : ''}`}>
          <View className="gap-2">
            <View className="flex-row items-center justify-between gap-2">
              <Text className="font-bold text-base text-ink-900">Görev {requirement.duty}</Text>
              <Text className={`font-semibold text-sm ${requirement.open > 0 ? 'text-flame-700' : 'text-brand-700'}`}>
                {requirement.assigned}/{requirement.required} kişi
                {requirement.open > 0 ? ` · ${requirement.open} eksik` : ''}
              </Text>
            </View>
            <ProgressBar value={requirement.assigned} total={requirement.required} />
          </View>
          {requirement.assignments.map((assignment) => (
            <View key={assignment.id} className="min-h-[40px] flex-row items-center gap-3">
              <Avatar fullName={assignment.fullName} code={assignment.employeeCode} size="sm" />
              <Text className="flex-1 font-medium text-base text-ink-900">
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
          {requirement.assignments.length === 0 && !actions.onAssign ? (
            <Text className="text-sm text-ink-500">Henüz kimse atanmadı.</Text>
          ) : null}
          {actions.onAssign && requirement.open > 0 ? (
            <Pressable
              accessibilityRole="button"
              accessibilityLabel={`${actions.assignLabel ?? 'Kişi ata'}, Görev ${requirement.duty}`}
              onPress={() => actions.onAssign?.(requirement)}
              className="min-h-[48px] flex-row items-center gap-3 rounded-xl border-2 border-dashed border-flame-500 bg-flame-50 px-3 hover:bg-flame-100 active:bg-flame-100"
            >
              <Ionicons name="person-add" size={19} color={COLORS.flame600} />
              <Text className="flex-1 font-semibold text-base text-flame-700">{actions.assignLabel ?? 'Kişi ata'}</Text>
              <Text className="font-medium text-sm text-flame-700">{requirement.open} boş yer</Text>
            </Pressable>
          ) : null}
        </View>
      ))}
    </View>
  );
}
