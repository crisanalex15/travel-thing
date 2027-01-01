import { Alert, Box } from '@mantine/core'
import { AdvancedMarker, Map, Pin, Polyline, useMap } from '@vis.gl/react-google-maps'
import { useEffect } from 'react'
import { mapsApiKey, mapsMapId } from './config'
import { markerLabel } from './markers'
import type { PlacePoint } from './places'
import { isRoundTrip, type RoutePath } from './routeLegs'

/** Centrul României, când nu e ales niciun punct. */
const ROMANIA = { lat: 45.9432, lng: 24.9668 }

export interface RouteMapProps {
  /** Punctele în ordine: plecarea, opririle, sosirea. */
  points: PlacePoint[]
  /** Liniile de desenat, codate (din răspunsul de calcul), fiecare cu direcția ei. */
  paths?: RoutePath[]
  height?: number | string
  /** Spațiul acoperit de panourile de deasupra hărții, ca traseul să rămână la vedere. */
  inset?: MapInset
}

export interface MapInset {
  top: number
  right: number
  bottom: number
  left: number
}

const NO_INSET: MapInset = { top: 0, right: 0, bottom: 0, left: 0 }
const MARGIN = 40

function FitToPoints({ points, inset }: { points: PlacePoint[]; inset: MapInset }) {
  const map = useMap()
  const { top, right, bottom, left } = inset
  useEffect(() => {
    if (!map || points.length === 0) {
      return
    }
    if (points.length === 1) {
      map.setCenter(points[0])
      map.setZoom(10)
      // Punctul ajunge în mijlocul zonei libere, nu sub panou.
      map.panBy((left - right) / -2, (top - bottom) / -2)
      return
    }
    const bounds = new google.maps.LatLngBounds()
    for (const point of points) {
      bounds.extend(point)
    }
    map.fitBounds(bounds, { top: top + MARGIN, right: right + MARGIN, bottom: bottom + MARGIN, left: left + MARGIN })
  }, [map, points, top, right, bottom, left])
  return null
}

/** Săgeți pe direcția de mers, ca să se vadă încotro merge fiecare linie. */
function arrows(): google.maps.IconSequence[] {
  return [
    {
      icon: { path: google.maps.SymbolPath.FORWARD_OPEN_ARROW, scale: 2.5, strokeWeight: 2, strokeOpacity: 1 },
      offset: '40px',
      repeat: '140px',
    },
  ]
}

/** Grosimea liniei: dusul e mai gros și stă sub întors, ca unde merg pe același drum să se vadă amândouă. */
const WEIGHT = { dus: 7, intors: 4 } as const
/** Conturul alb din jurul liniilor, ca să iasă din verdele hărții. */
const CASING = 4

/**
 * Harta cu traseul calculat și markerele numerotate (design, decizia 8).
 * Fiecare porțiune are culoarea ei, aceeași ca în lista porțiunilor de la cost.
 */
export function RouteMap({ points, paths = [], height = '100%', inset = NO_INSET }: RouteMapProps) {
  if (!mapsApiKey()) {
    return (
      <Box
        h={height}
        display="flex"
        style={{ alignItems: 'center', justifyContent: 'center', padding: `${inset.top}px ${inset.right}px ${inset.bottom}px ${inset.left}px` }}
      >
        <Alert color="yellow" variant="light" title="Harta nu e configurată" role="note" maw={420} m="md">
          Lipsește cheia Google Maps (`VITE_GOOGLE_MAPS_API_KEY`). Calculul merge în continuare, dar fără hartă și fără
          căutarea locurilor.
        </Alert>
      </Box>
    )
  }

  // Dus-întors: sosirea e aceeași cu plecarea, deci un singur marker acolo.
  const roundTrip = isRoundTrip(points)
  const markers = roundTrip ? points.slice(0, -1) : points

  return (
    <Box h={height} mih={280}>
      <Map
        mapId={mapsMapId()}
        defaultCenter={ROMANIA}
        defaultZoom={6}
        gestureHandling="greedy"
        disableDefaultUI={false}
        style={{ width: '100%', height: '100%' }}
      >
        <FitToPoints points={points} inset={inset} />
        {markers.map((point, index) => (
          <AdvancedMarker key={`${index}-${point.lat}-${point.lng}`} position={point} title={point.name}>
            <Pin
              background="#1f2d27"
              borderColor="#ffffff"
              glyphColor="#ffffff"
              scale={1.1}
              glyph={markerLabel(index, roundTrip ? markers.length + 1 : markers.length)}
            />
          </AdvancedMarker>
        ))}
        {/* Toate contururile dedesubt, ca unul să nu acopere linia altei porțiuni. */}
        {paths.map((path, index) => (
          <Polyline
            key={`contur-${index}`}
            encodedPath={path.polyline}
            strokeColor="#ffffff"
            strokeOpacity={0.95}
            strokeWeight={WEIGHT[path.direction] + CASING}
            zIndex={0}
          />
        ))}
        {paths.map((path, index) => (
          <Polyline
            key={`linie-${index}`}
            encodedPath={path.polyline}
            strokeColor={path.color}
            strokeOpacity={1}
            strokeWeight={WEIGHT[path.direction]}
            zIndex={path.direction === 'dus' ? 1 : 2}
            icons={arrows()}
          />
        ))}
      </Map>
    </Box>
  )
}
