import { useEffect, useRef } from 'react';
import * as signalR from '@microsoft/signalr';
import { useQueryClient } from '@tanstack/react-query';
import { buildHubUrl } from '../api/apiConfig';
import { getAccessToken } from '../utils/authSession';
import { queryKeys } from './queryKeys';
import type { CourtAvailabilityDto, SlotAvailabilityEventDto, SlotStatus } from '../types/booking';

function getCurrentUserIdFromToken(): string | null {
  try {
    const token = getAccessToken();
    if (!token) return null;
    const parts = token.split('.');
    if (parts.length < 2) return null;
    const payload = JSON.parse(atob(parts[1].replace(/-/g, '+').replace(/_/g, '/')));
    return (
      payload?.nameid ||
      payload?.sub ||
      payload?.['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ||
      null
    );
  } catch {
    return null;
  }
}

interface UseBookingRealtimeOptions {
  venueId: string | null;
  date: string;
  onRemoteEvents?: (events: SlotAvailabilityEventDto[]) => void;
}

export function useBookingRealtime({ venueId, date, onRemoteEvents }: UseBookingRealtimeOptions) {
  const queryClient = useQueryClient();
  const onRemoteEventsRef = useRef(onRemoteEvents);
  onRemoteEventsRef.current = onRemoteEvents;

  useEffect(() => {
    if (!venueId || !date) {
      return;
    }

    let cancelled = false;
    const connection = new signalR.HubConnectionBuilder()
      .withUrl(buildHubUrl('/hubs/booking'), {
        accessTokenFactory: () => getAccessToken() || '',
      })
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    const applySlotEvents = (events: SlotAvailabilityEventDto[]) => {
      if (!Array.isArray(events) || events.length === 0) return;

      const currentUserId = getCurrentUserIdFromToken()?.toLowerCase() ?? null;

      queryClient.setQueryData<CourtAvailabilityDto[]>(
        queryKeys.venueAvailability(venueId, date),
        (prev) => {
          if (!prev) return prev;

          return prev.map((court) => {
            const courtEvents = events.filter(
              (e) => e.courtId.toLowerCase() === court.courtId.toLowerCase(),
            );
            if (courtEvents.length === 0) return court;

            return {
              ...court,
              timeSlots: court.timeSlots.map((slot) => {
                const slotStart = new Date(slot.startTime).getTime();
                const slotEnd = new Date(slot.endTime).getTime();

                const matched = courtEvents.find((e) => {
                  const evStart = new Date(e.startTime).getTime();
                  const evEnd = new Date(e.endTime).getTime();
                  return evStart < slotEnd && evEnd > slotStart;
                });

                if (!matched) return slot;

                if (matched.eventType === 'RELEASED' || matched.eventType === 'CANCELLED') {
                  return {
                    ...slot,
                    isAvailable: true,
                    slotStatus: 'AVAILABLE' as SlotStatus,
                    holdExpiresAt: null,
                  };
                }

                if (matched.eventType === 'BLOCKED') {
                  return {
                    ...slot,
                    isAvailable: false,
                    slotStatus: 'BLOCKED' as SlotStatus,
                    holdExpiresAt: null,
                  };
                }

                if (matched.eventType === 'BOOKED') {
                  return {
                    ...slot,
                    isAvailable: false,
                    slotStatus: 'BOOKED' as SlotStatus,
                    holdExpiresAt: null,
                  };
                }

                // HELD
                const isMine =
                  Boolean(currentUserId) &&
                  Boolean(matched.userId) &&
                  matched.userId!.toLowerCase() === currentUserId;

                return {
                  ...slot,
                  isAvailable: isMine,
                  slotStatus: (isMine ? 'HELD_BY_ME' : 'HELD_BY_OTHER') as SlotStatus,
                  holdExpiresAt: matched.holdExpiresAt ?? null,
                };
              }),
            };
          });
        },
      );

      onRemoteEventsRef.current?.(events);
    };

    connection.on('SlotAvailabilityChanged', applySlotEvents);

    connection.onreconnected(() => {
      if (!cancelled) {
        void connection.invoke('JoinVenueDateGroup', venueId, date);
        void queryClient.invalidateQueries({ queryKey: queryKeys.venueAvailability(venueId, date) });
      }
    });

    connection
      .start()
      .then(() => {
        if (cancelled) {
          void connection.stop();
          return;
        }
        return connection.invoke('JoinVenueDateGroup', venueId, date);
      })
      .catch((err) => {
        if (!cancelled) {
          console.warn('BookingHub SignalR connection error:', err);
        }
      });

    return () => {
      cancelled = true;
      connection.off('SlotAvailabilityChanged', applySlotEvents);
      if (connection.state === signalR.HubConnectionState.Connected) {
        void connection
          .invoke('LeaveVenueDateGroup', venueId, date)
          .catch(() => undefined)
          .finally(() => void connection.stop());
      } else {
        void connection.stop();
      }
    };
  }, [venueId, date, queryClient]);
}
