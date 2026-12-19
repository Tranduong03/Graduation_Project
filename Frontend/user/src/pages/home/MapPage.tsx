import { useState, useEffect, useRef, useMemo, useCallback } from 'react';
import MainLayout from '../../components/layout/MainLayout';
import { usePublicVenues, useSportCategories } from '../../hooks/queries/usePublicQueries';
import { useFavoriteVenues } from '../../hooks/queries/useFavoriteQueries';
import { useToggleFavorite } from '../../hooks/mutations/useFavoriteMutations';
import { getSportEmojiFromCategories, getSportColorFromCategories, FALLBACK_SPORTS } from '../../utils/sport';
import { loadGoogleMapsScript } from '../../utils/googleMapsLoader';
import { getAccessToken } from '../../utils/authSession';
import { 
  Search, 
  SlidersHorizontal, 
  Locate,
  Layers,
  Compass
} from 'lucide-react';
import VenueDetailSheet from './VenueDetailSheet';
import { useToast } from '../../context/ToastContext';

// Type definitions
interface MapVenue {
  id: string;
  name: string;
  address: string;
  description: string;
  operatingStartHour: string;
  operatingEndHour: string;
  venueScale: number;
  contactPhone: string;
  sportTypes: string[];
  avatarUrl?: string;
  lat: number;
  lng: number;
  distance: number;
  minPrice: number;
  rating: number;
}

interface GoogleMapLike {
  panTo: (coords: { lat: number; lng: number }) => void;
  setZoom: (zoom: number) => void;
  getMapTypeId: () => string;
  setMapTypeId: (mapTypeId: string) => void;
}

interface GoogleMarkerLike {
  setMap: (map: GoogleMapLike | null) => void;
  addListener: (event: string, handler: () => void) => void;
}

export default function MapPage() {
  const { toast } = useToast();
  // 1. Coordinates and Location States (Default: HCMC Center)
  const [userCoords, setUserCoords] = useState({ lat: 10.8231, lng: 106.6297 });
  const initialCoordsRef = useRef(userCoords);
  const [locating, setLocating] = useState(false);

  // 2. Google Maps API States
  const [mapApiLoaded, setMapApiLoaded] = useState(() => Boolean(window.google?.maps));
  const mapRef = useRef<HTMLDivElement | null>(null);
  const [mapInstance, setMapInstance] = useState<GoogleMapLike | null>(null);
  const markersRef = useRef<GoogleMarkerLike[]>([]);

  // 3. Search & Filtering
  const [searchTerm, setSearchTerm] = useState('');
  const [selectedSport, setSelectedSport] = useState<string | null>(null);
  const [maxDistance, setMaxDistance] = useState<number>(5); // default 5km radius
  const [showFilters, setShowFilters] = useState(false);

  // 4. Details bottom sheet
  const [selectedVenueId, setSelectedVenueId] = useState<string | null>(null);
  const [isSheetOpen, setIsSheetOpen] = useState(false);

  const { data: favoriteVenues = [] } = useFavoriteVenues();
  const toggleFavoriteMutation = useToggleFavorite();
  const favorites = favoriteVenues.map((fav) => fav.venueId);

  const toggleFavorite = async (vId: string) => {
    if (!getAccessToken()) {
      toast.warning('Vui lòng đăng nhập để lưu sân yêu thích.');
      return;
    }
    try {
      const result = await toggleFavoriteMutation.mutateAsync(vId);
      toast.success(result.isFavorite ? 'Đã thêm vào danh sách yêu thích' : 'Đã xóa khỏi danh sách yêu thích');
    } catch {
      toast.error('Không thể cập nhật danh sách yêu thích.');
    }
  };

  // Fetch venues from backend
  const { data: rawVenues } = usePublicVenues();
  const { data: sportsData = [] } = useSportCategories();

  const sports = sportsData.length > 0 ? sportsData : FALLBACK_SPORTS;

  // Dynamic Google Maps Script Loader
  useEffect(() => {
    let cancelled = false;
    const apiKey = import.meta.env.VITE_GOOGLE_MAPS_API_KEY || '';
    loadGoogleMapsScript(apiKey)
      .then(() => {
        if (!cancelled) {
          setMapApiLoaded(true);
        }
      })
      .catch((err) => console.error('Google Maps load error:', err));

    return () => {
      cancelled = true;
    };
  }, []);

  // GPS Location Handler
  const handleGetCurrentLocation = () => {
    if (!navigator.geolocation) {
      toast.warning("Trình duyệt không hỗ trợ định vị GPS.");
      return;
    }
    setLocating(true);
    navigator.geolocation.getCurrentPosition(
      (position) => {
        const { latitude, longitude } = position.coords;
        const newCoords = { lat: latitude, lng: longitude };
        setUserCoords(newCoords);
        setLocating(false);

        // Center map to new coordinates
        if (mapInstance) {
          mapInstance.panTo(newCoords);
          mapInstance.setZoom(15);
        }
      },
      (error) => {
        console.error(error);
        toast.warning("Không thể định vị GPS. Sử dụng vị trí mô phỏng mặc định.");
        setLocating(false);
      },
      { enableHighAccuracy: true, timeout: 8000 }
    );
  };

  // Generate stable mock coords around the user's coordinates for venues
  const getVenueCoords = (id: string, userLat: number, userLng: number) => {
    let hash = 0;
    for (let i = 0; i < id.length; i++) {
      hash = id.charCodeAt(i) + ((hash << 5) - hash);
    }
    // Generate random but stable offsets around the user coordinates (within ~5km)
    const latFactor = (hash % 100) / 100;
    const lngFactor = ((hash >> 8) % 100) / 100;
    
    // Max offset around 0.035 degrees (~4km)
    const offsetLat = latFactor * 0.03; 
    const offsetLng = lngFactor * 0.03;
    
    const lat = userLat + offsetLat;
    const lng = userLng + offsetLng;
    
    // Haversine approximation
    const distance = Math.sqrt(offsetLat * offsetLat + offsetLng * offsetLng) * 111.32; 

    // Stable price and ratings
    const minPrice = 80000 + (Math.abs(hash) % 18) * 10000;
    const rating = 4.2 + (Math.abs(hash) % 9) * 0.1;

    return { lat, lng, distance, minPrice, rating };
  };

  // Compute final venues list with coordinates
  const venues: MapVenue[] = useMemo(
    () =>
      (rawVenues ?? []).map((v) => {
        const coords = getVenueCoords(v.id, userCoords.lat, userCoords.lng);
        return {
          id: v.id,
          name: v.name,
          address: v.address,
          description: v.description || 'Sân chơi chất lượng cao, đầy đủ tiện ích và dịch vụ hiện đại.',
          operatingStartHour: v.operatingStartHour || '06:00',
          operatingEndHour: v.operatingEndHour || '22:00',
          venueScale: v.venueScale || 3,
          contactPhone: '0901223344',
          sportTypes: v.sportTypes || ['Cầu lông'],
          avatarUrl: v.avatarUrl ?? undefined,
          lat: coords.lat,
          lng: coords.lng,
          distance: coords.distance,
          minPrice: typeof v.minPrice === 'number' && v.minPrice > 0 ? v.minPrice : coords.minPrice,
          rating: typeof v.rating === 'number' && v.rating > 0 ? v.rating : coords.rating,
        };
      }),
    [rawVenues, userCoords.lat, userCoords.lng],
  );

  // Filters calculation
  const filteredVenues = useMemo(
    () =>
      venues.filter((v) => {
        const matchesSearch =
          v.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
          v.address.toLowerCase().includes(searchTerm.toLowerCase());
        const matchesSport = !selectedSport || v.sportTypes.includes(selectedSport);
        const matchesDistance = v.distance <= maxDistance;
        return matchesSearch && matchesSport && matchesDistance;
      }),
    [venues, searchTerm, selectedSport, maxDistance],
  );

  // List of all sport options
  const allSports = sports.map((s) => s.name);

  // Helper colors and emojis for marker styling
  const getSportColor = useCallback(
    (sportName: string) => getSportColorFromCategories(sportName, sports),
    [sports],
  );

  const getSportEmoji = useCallback(
    (sportName: string) => {
      const emoji = getSportEmojiFromCategories(sportName, sports);
      return emoji === '🏆' ? '📍' : emoji;
    },
    [sports],
  );

  // Google Maps Instance initialization
  useEffect(() => {
    if (!mapApiLoaded || !mapRef.current || mapInstance || !window.google?.maps) return;

    const initCenter = initialCoordsRef.current;
    const map = new window.google.maps.Map(mapRef.current, {
      center: { lat: initCenter.lat, lng: initCenter.lng },
      zoom: 14,
      disableDefaultUI: true,
      zoomControl: false,
      mapTypeControl: false,
      scaleControl: false,
      streetViewControl: false,
      rotateControl: false,
      fullscreenControl: false,
      styles: [
        {
          featureType: 'poi.business',
          elementType: 'labels',
          stylers: [{ visibility: 'off' }]
        },
        {
          featureType: 'poi.park',
          elementType: 'geometry',
          stylers: [{ color: '#e8f5e9' }]
        }
      ]
    });

    setMapInstance(map);

    // Initial User marker (Pulsing blue dot)
    new window.google.maps.Marker({
      position: { lat: initCenter.lat, lng: initCenter.lng },
      map: map,
      title: 'Vị trí của bạn',
      icon: {
        url: `data:image/svg+xml;utf-8,${encodeURIComponent(
          `<svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
            <circle cx="12" cy="12" r="10" fill="#3b82f6" fill-opacity="0.2"/>
            <circle cx="12" cy="12" r="6" fill="#3b82f6" stroke="#ffffff" stroke-width="2"/>
          </svg>`
        )}`,
        scaledSize: new window.google.maps.Size(24, 24),
        anchor: new window.google.maps.Point(12, 12)
      }
    });
  }, [mapApiLoaded, mapInstance]);

  // Sync user location coordinates with Map pan
  useEffect(() => {
    if (mapInstance) {
      mapInstance.panTo(userCoords);
    }
  }, [userCoords, mapInstance]);

  // Update Markers dynamically when venues change or selectedVenueId changes
  useEffect(() => {
    if (!mapInstance || !window.google?.maps) return;

    // Remove old markers
    markersRef.current.forEach(m => m.setMap(null));
    markersRef.current = [];

    // Add new markers
    filteredVenues.forEach(venue => {
      const isSelected = selectedVenueId === venue.id;
      const primarySport = venue.sportTypes[0] || 'Cầu lông';
      const color = getSportColor(primarySport);
      const emoji = getSportEmoji(primarySport);

      const marker = new window.google.maps.Marker({
        position: { lat: venue.lat, lng: venue.lng },
        map: mapInstance,
        title: venue.name,
        icon: {
          url: `data:image/svg+xml;utf-8,${encodeURIComponent(
            `<svg xmlns="http://www.w3.org/2000/svg" width="36" height="46" viewBox="0 0 36 46">
              <path d="M18 0C8.1 0 0 8.1 0 18c0 14 18 28 18 28s18-14 18-28C36 8.1 27.9 0 18 0z" fill="${isSelected ? '#dc2626' : color}" stroke="#ffffff" stroke-width="1.5"/>
              <circle cx="18" cy="18" r="11" fill="white"/>
              <text x="18" y="22" font-size="12" text-anchor="middle" font-family="sans-serif">${emoji}</text>
            </svg>`
          )}`,
          scaledSize: new window.google.maps.Size(36, 46),
          anchor: new window.google.maps.Point(18, 46)
        }
      });

      marker.addListener('click', () => {
        setSelectedVenueId(venue.id);
        setIsSheetOpen(true);
        mapInstance.panTo({ lat: venue.lat, lng: venue.lng });
      });

      markersRef.current.push(marker);
    });
  }, [filteredVenues, mapInstance, selectedVenueId, getSportColor, getSportEmoji]);

  return (
    <MainLayout noPaddingBottom={true}>
      <div style={{
        display: 'flex',
        flexDirection: 'column',
        height: '100vh',
        position: 'relative',
        fontFamily: "'Montserrat', sans-serif"
      }}>
        
        {/* Google Map Container */}
        <div 
          ref={mapRef} 
          style={{ 
            width: '100%', 
            maxWidth: 480,
            height: '100vh', 
            position: 'fixed', 
            top: 0, 
            left: '50%',
            transform: 'translateX(-50%)',
            zIndex: 1 
          }} 
        />

        {/* Fallback mockup UI if Google API is loading or not working */}
        {!mapApiLoaded && (
          <div style={{
            position: 'absolute',
            top: 0, left: 0, right: 0, bottom: 0,
            backgroundColor: '#e2e8f0',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            zIndex: 0,
            flexDirection: 'column',
            color: '#64748b',
            gap: 12
          }}>
            <Compass className="animate-spin" size={32} />
            <span style={{ fontSize: 13, fontWeight: 600 }}>Đang tải Bản đồ Google Maps...</span>
          </div>
        )}

        {/* 1. Floating Top Controls Overlay */}
        <div style={{
          position: 'absolute',
          top: 16,
          left: 16,
          right: 16,
          zIndex: 10,
          display: 'flex',
          flexDirection: 'column',
          gap: 12,
          pointerEvents: 'none'
        }}>
          {/* A. Search Bar Box */}
          <div style={{
            display: 'flex',
            alignItems: 'center',
            backgroundColor: 'white',
            borderRadius: 24,
            padding: '4px 16px',
            boxShadow: '0 4px 12px rgba(0,0,0,0.1)',
            height: 48,
            pointerEvents: 'auto',
            gap: 10
          }}>
            {/* Custom Brand Logo */}
            <div style={{
              width: 24,
              height: 24,
              backgroundColor: '#10b981',
              borderRadius: '50%',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              fontWeight: 800,
              color: 'white',
              fontSize: 12,
              fontStyle: 'italic'
            }}>
              S
            </div>
            
            <input 
              type="text" 
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              placeholder="Tìm kiếm sân quanh đây..."
              style={{
                flex: 1,
                border: 'none',
                outline: 'none',
                fontSize: 13,
                color: '#1e293b',
                fontFamily: 'inherit'
              }}
            />

            <button 
              onClick={() => setShowFilters(!showFilters)}
              style={{
                border: 'none',
                background: 'none',
                color: showFilters ? '#10b981' : '#64748b',
                cursor: 'pointer',
                display: 'flex',
                alignItems: 'center'
              }}
            >
              <SlidersHorizontal size={18} />
            </button>
            
            <div style={{ width: '1px', height: '20px', backgroundColor: '#e2e8f0' }} />

            <Search size={18} color="#64748b" />
          </div>

          {/* B. Sport Filter Pills Horizontal Row */}
          <div style={{
            display: 'flex',
            gap: 8,
            overflowX: 'auto',
            paddingBottom: 4,
            pointerEvents: 'auto',
            scrollbarWidth: 'none'
          }}>
            {/* All Sports Pill */}
            <button
              onClick={() => setSelectedSport(null)}
              style={{
                display: 'flex',
                alignItems: 'center',
                gap: 6,
                padding: '8px 16px',
                borderRadius: 20,
                border: selectedSport === null ? '1.5px solid #10b981' : '1px solid #e2e8f0',
                backgroundColor: 'white',
                color: selectedSport === null ? '#10b981' : '#1e293b',
                fontSize: 12,
                fontWeight: 600,
                cursor: 'pointer',
                whiteSpace: 'nowrap',
                boxShadow: '0 2px 6px rgba(0,0,0,0.05)'
              }}
            >
              Tất cả
            </button>

            {/* Sport Specific Pills */}
            {allSports.map((sport: string) => {
              const active = selectedSport === sport;
              const color = getSportColor(sport);
              const emoji = getSportEmoji(sport);
              return (
                <button
                  key={sport}
                  onClick={() => setSelectedSport(sport)}
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    gap: 6,
                    padding: '8px 16px',
                    borderRadius: 20,
                    border: active ? `1.5px solid ${color}` : '1px solid #e2e8f0',
                    backgroundColor: 'white',
                    color: active ? color : '#1e293b',
                    fontSize: 12,
                    fontWeight: 600,
                    cursor: 'pointer',
                    whiteSpace: 'nowrap',
                    boxShadow: '0 2px 6px rgba(0,0,0,0.05)'
                  }}
                >
                  <span style={{ fontSize: 13 }}>{emoji}</span>
                  {sport}
                </button>
              );
            })}
          </div>

          {/* C. Hidden Distance Range Slider Panel */}
          {showFilters && (
            <div style={{
              backgroundColor: 'white',
              borderRadius: 12,
              padding: 14,
              boxShadow: '0 4px 12px rgba(0,0,0,0.08)',
              pointerEvents: 'auto',
              border: '1px solid #e2e8f0',
              marginTop: -4
            }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 12, marginBottom: 6 }}>
                <span style={{ color: '#64748b', fontWeight: 600 }}>Bán kính tìm kiếm</span>
                <span style={{ color: '#10b981', fontWeight: 700 }}>{maxDistance} km</span>
              </div>
              <input 
                type="range" 
                min="1" 
                max="10" 
                step="0.5"
                value={maxDistance}
                onChange={(e) => setMaxDistance(parseFloat(e.target.value))}
                style={{
                  width: '100%',
                  accentColor: '#10b981',
                  height: 4,
                  cursor: 'pointer'
                }}
              />
              <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 9, color: '#94a3b8', marginTop: 4 }}>
                <span>1 km</span>
                <span>5 km</span>
                <span>10 km</span>
              </div>
            </div>
          )}
        </div>

        {/* 2. Floating Action Controls Bottom-Right */}
        <div style={{
          position: 'absolute',
          bottom: isSheetOpen ? 210 : 80, // Shift up if venue card details is visible
          right: 16,
          zIndex: 10,
          display: 'flex',
          flexDirection: 'column',
          gap: 12,
          transition: 'bottom 0.3s cubic-bezier(0.4, 0, 0.2, 1)'
        }}>
          {/* Map Layer Mode Toggle Mock */}
          <button 
            onClick={() => {
              if (mapInstance) {
                const currentType = mapInstance.getMapTypeId();
                mapInstance.setMapTypeId(currentType === 'roadmap' ? 'hybrid' : 'roadmap');
              }
            }}
            style={{
              width: 44,
              height: 44,
              borderRadius: '50%',
              backgroundColor: 'white',
              border: 'none',
              boxShadow: '0 4px 10px rgba(0,0,0,0.15)',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              cursor: 'pointer',
              color: '#326441'
            }}
          >
            <Layers size={20} />
          </button>

          {/* Current GPS Target Location Button */}
          <button 
            onClick={handleGetCurrentLocation}
            style={{
              width: 44,
              height: 44,
              borderRadius: '50%',
              backgroundColor: '#326441',
              border: 'none',
              boxShadow: '0 4px 10px rgba(0,0,0,0.25)',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              cursor: 'pointer',
              color: 'white'
            }}
          >
            <Locate size={20} className={locating ? "animate-pulse" : ""} />
          </button>
        </div>

        {/* 3. Bottom Information Sheet Overlay (Reused VenueDetailSheet) */}
        <VenueDetailSheet
          venueId={selectedVenueId}
          isOpen={isSheetOpen}
          onClose={() => setIsSheetOpen(false)}
          favorites={favorites}
          onToggleFavorite={toggleFavorite}
        />
      </div>
    </MainLayout>
  );
}

